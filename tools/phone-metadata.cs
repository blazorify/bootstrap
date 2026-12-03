#:property JsonSerializerIsReflectionEnabledByDefault=true
// Turns Google's libphonenumber metadata into the phone data this library ships.
// Run from the repository root: dotnet run tools/phone-metadata.cs v9.0.44
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var tag = args.Length > 0 ? args[0] : "v9.0.44";
var source = $"https://raw.githubusercontent.com/google/libphonenumber/{tag}";
var target = Path.Combine("src", "Resources", "Phone");

using (var http = new HttpClient()) {
	var xml = XDocument.Parse(await http.GetStringAsync($"{source}/resources/PhoneNumberMetadata.xml"));
	var license = await http.GetStringAsync($"{source}/LICENSE");
	var territories = new List<Object>();
	var shared = xml.Descendants("territory").GroupBy(territory => territory.Attribute("countryCode")!.Value).Where(code => code.Count() > 1).Select(code => code.Key).ToHashSet();

	foreach (var territory in xml.Descendants("territory")) {
		var id = territory.Attribute("id")!.Value;

		// "001" holds the numbers of no country, such as satellite services: there is no flag to pick.
		if (id == "001") {
			continue;
		}

		var prefix = (String?)territory.Attribute("nationalPrefix");
		var rule = Resolve((String?)territory.Attribute("nationalPrefixFormattingRule"), prefix);
		var formats = territory.Elements("availableFormats").Elements("numberFormat").Select(format => new {
			pattern = Squeeze((String?)format.Attribute("pattern")),
			leading = format.Elements("leadingDigits").Select(digits => Squeeze(digits.Value)).LastOrDefault(),
			format = format.Element("format")!.Value.Trim(),
			intl = format.Element("intlFormat")?.Value.Trim(),
			rule = Resolve((String?)format.Attribute("nationalPrefixFormattingRule"), prefix) ?? rule,
		}).ToList();

		territories.Add(new {
			id,
			code = territory.Attribute("countryCode")!.Value,
			main = (String?)territory.Attribute("mainCountryForCode") == "true" ? true : (Boolean?)null,
			prefix,
			prefixForParsing = Squeeze((String?)territory.Attribute("nationalPrefixForParsing")),
			prefixTransform = (String?)territory.Attribute("nationalPrefixTransformRule"),
			leading = Squeeze((String?)territory.Attribute("leadingDigits")),
			pattern = Squeeze(territory.Element("generalDesc")?.Element("nationalNumberPattern")?.Value),
			// Countries sharing a code, such as +1, tell their numbers apart only by the patterns of each kind of line.
			detect = shared.Contains(territory.Attribute("countryCode")!.Value) ? Detect(territory) : null,
			formats = formats.Count == 0 ? null : formats,
		});
	}

	var options = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

	File.WriteAllText(Path.Combine(target, "phone-metadata.json"), JsonSerializer.Serialize(new { version = tag, territories }, options) + "\n");
	File.WriteAllText(Path.Combine(target, "LICENSE-libphonenumber.txt"), $"Phone formats from Google's libphonenumber {tag}, https://github.com/google/libphonenumber\n\n{license}");

	Console.WriteLine($"{territories.Count} territories from libphonenumber {tag}");
}

static String? Squeeze(String? pattern) {
	return pattern is null ? null : Regex.Replace(pattern, @"\s+", String.Empty);
}

static String? Detect(XElement territory) {
	var kinds = territory.Elements().Where(kind => kind.Name.LocalName != "generalDesc").Select(kind => Squeeze(kind.Element("nationalNumberPattern")?.Value)).OfType<String>().ToList();

	return kinds.Count == 0 ? null : String.Join("|", kinds.Select(kind => $"(?:{kind})"));
}

static String? Resolve(String? rule, String? prefix) {
	return rule?.Replace("$NP", prefix ?? String.Empty);
}
