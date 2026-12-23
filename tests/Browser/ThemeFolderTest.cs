using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Blazorify.Bootstrap.Tests.Browser;

/// <summary>
/// The folder a site unpacks its themes into, next to other sites on the same machine.
/// </summary>
public sealed class ThemeFolderTest {
	/// <summary>
	/// Two sites on different versions of a theme each keep their own files and stylesheet when they start
	/// together. They wrote the same files, and one could serve the other's stylesheet until it restarted.
	/// </summary>
	[Fact]
	public async Task TwoVersions_KeepTheirOwnStylesheet() {
		var first = this.Theme("first");
		var second = this.Theme("second");

		await using var firstSite = await this.Start(first);
		await using var secondSite = await this.Start(second);

		var answers = await Task.WhenAll(this.Get(firstSite), this.Get(secondSite));

		Assert.Contains(".first", answers[0]);
		Assert.Contains(".second", answers[1]);

		var firstFolder = this.FolderOf(firstSite, first);
		var secondFolder = this.FolderOf(secondSite, second);

		Assert.Contains(".first", File.ReadAllText(Path.Combine(firstFolder, "index.scss")));
		Assert.Contains(".second", File.ReadAllText(Path.Combine(secondFolder, "index.scss")));
	}

	/// <summary>
	/// A site whose files the next one may not write to, as when they run as different users, does not stop the
	/// next one from serving its stylesheet. That one answered every request with a 500.
	/// </summary>
	[Fact]
	public async Task FilesOfAnotherUser_AreNotInTheWay() {
		if (OperatingSystem.IsWindows()) {
			return;
		}

		var first = this.Theme("first");

		await using var firstSite = await this.Start(first);
		await this.Get(firstSite);

		var folder = this.FolderOf(firstSite, first);
		var index = Path.Combine(folder, "index.scss");

		File.SetUnixFileMode(index, UnixFileMode.UserRead);
		File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);

		try {
			await using var secondSite = await this.Start(this.Theme("second"));

			Assert.Contains(".second", await this.Get(secondSite));
		} finally {
			File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			File.SetUnixFileMode(index, UnixFileMode.UserRead | UnixFileMode.UserWrite);
		}
	}

	/// <summary>
	/// The files are gone when their site has stopped, and those of a site that still runs are left alone.
	/// </summary>
	[Fact]
	public async Task TheFolder_GoesWithItsSite() {
		var theme = this.Theme("same");
		var stopped = await this.Start(theme);

		await using var running = await this.Start(theme);

		await this.Get(stopped);
		await this.Get(running);

		var stoppedFolder = this.FolderOf(stopped, theme);
		var runningFolder = this.FolderOf(running, theme);

		Assert.True(Directory.Exists(stoppedFolder));

		await stopped.DisposeAsync();

		Assert.False(Directory.Exists(stoppedFolder));
		Assert.False(Directory.Exists(Path.GetDirectoryName(stoppedFolder)));
		Assert.True(File.Exists(Path.Combine(runningFolder, "index.scss")));
	}

	/// <summary>
	/// Only the user the site runs as can look into its folder. Others could read it, and make it first.
	/// </summary>
	[Fact]
	public async Task TheFolder_IsForItsUserOnly() {
		if (OperatingSystem.IsWindows()) {
			return;
		}

		var theme = this.Theme("private");

		await using var site = await this.Start(theme);

		var folder = Path.GetDirectoryName(this.FolderOf(site, theme))!;

		Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));
	}

	/// <summary>
	/// A theme that is first asked for after the system has cleaned the whole folder away is served all the same,
	/// from a new folder that is as private as the first and goes with the site too. It failed until a restart.
	/// </summary>
	[Fact]
	public async Task ACleanedAwayFolder_IsMadeAgain() {
		var theme = this.ThemeOnBootstrap();
		var site = await this.Start(theme);

		await this.Get(site, "bootstrap");

		Directory.Delete(this.SiteFolderOf(site), recursive: true);

		Assert.Contains(".btn-primary", await this.Get(site));

		var folder = this.SiteFolderOf(site);

		if (!OperatingSystem.IsWindows()) {
			Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));
		}

		await site.DisposeAsync();

		Assert.False(Directory.Exists(folder));
	}

	/// <summary>
	/// The system cleans files away one by one, by their age. The missing ones are written again, and the ones that
	/// are still there are left alone, because another theme may be reading them.
	/// </summary>
	[Fact]
	public async Task CleanedAwayFiles_AreWrittenAgain() {
		var theme = this.ThemeOnBootstrap();

		await using var site = await this.Start(theme);

		await this.Get(site, "bootstrap");

		var bootstrap = Path.Combine(this.SiteFolderOf(site), "Blazorify.Bootstrap.Resources", "bootstrap");
		var kept = Path.Combine(bootstrap, "_card.scss");
		var written = File.GetLastWriteTimeUtc(kept);

		File.Delete(Path.Combine(bootstrap, "_buttons.scss"));
		Directory.Delete(Path.Combine(bootstrap, "mixins"), recursive: true);

		Assert.Contains(".btn-primary", await this.Get(site));
		Assert.Equal(written, File.GetLastWriteTimeUtc(kept));
	}

	private BootstrapThemeOptions ThemeOnBootstrap() {
		return new BootstrapThemeOptions {
			Assembly = new ThemeAssembly($"Themes.{nameof(ThemeFolderTest)}.index.scss", "@import \"bootstrap/bootstrap.scss\";"),
			Namespace = $"Themes.{nameof(ThemeFolderTest)}",
		};
	}

	private String SiteFolderOf(WebApplication site) {
		return site.Services.GetRequiredService<SiteFolder>().Path;
	}

	private BootstrapThemeOptions Theme(String version) {
		return new BootstrapThemeOptions {
			Assembly = new ThemeAssembly($"Themes.{nameof(ThemeFolderTest)}.index.scss", $".{version} {{ order: 1; }}"),
			Namespace = $"Themes.{nameof(ThemeFolderTest)}",
		};
	}

	private String FolderOf(WebApplication site, BootstrapThemeOptions theme) {
		return site.Services.GetRequiredService<ResourceFileManager>().EnsureThemeOnDisk(theme);
	}

	private async Task<WebApplication> Start(BootstrapThemeOptions theme) {
		var builder = WebApplication.CreateBuilder();

		builder.WebHost.UseUrls("http://127.0.0.1:0");
		builder.Services.AddBlazorify(options => options.Themes.Add("versioned", theme));

		var site = builder.Build();

		site.UseBlazorify();

		await site.StartAsync();

		return site;
	}

	private async Task<String> Get(WebApplication site, String theme = "versioned") {
		var addresses = site.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;

		using var client = new HttpClient();
		using var response = await client.GetAsync($"{addresses.First()}/_blazorify/bootstrap/{theme}.css");

		var body = await response.Content.ReadAsStringAsync();

		Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {body}");

		return body;
	}

	/// <summary>
	/// One version of a theme's package: the same resource name as another version, with other contents.
	/// </summary>
	private sealed class ThemeAssembly : Assembly {
		private readonly String name;
		private readonly String content;

		public ThemeAssembly(String name, String content) {
			this.name = name;
			this.content = content;
		}

		public override String FullName {
			get {
				return $"Theme {this.content}";
			}
		}

		public override String[] GetManifestResourceNames() {
			return [this.name];
		}

		public override Stream GetManifestResourceStream(String name) {
			return new MemoryStream(Encoding.UTF8.GetBytes(this.content));
		}
	}
}
