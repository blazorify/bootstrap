using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Blazorify.Bootstrap {
	public class ResourceFileManager {
		private readonly ConcurrentDictionary<String, ThemeFolder> folders = new(StringComparer.OrdinalIgnoreCase);
		private readonly ILogger<ResourceFileManager> logger;
		private readonly SiteFolder siteFolder;

		public ResourceFileManager(ILogger<ResourceFileManager> logger) : this(logger, new SiteFolder()) {
		}

		internal ResourceFileManager(ILogger<ResourceFileManager> logger, SiteFolder siteFolder) {
			this.logger = logger;
			this.siteFolder = siteFolder;
		}

		/// <summary>
		/// Ensures the embedded SCSS resources for a theme exist on disk and returns the root directory.
		/// </summary>
		public String EnsureThemeOnDisk(BootstrapThemeOptions theme) {
			var tempRoot = Path.Combine(this.siteFolder.Path, theme.Namespace);
			var folder = this.folders.GetOrAdd(theme.Namespace, _ => new ThemeFolder());

			// Written once, while the others wait: a compiler reading a half-written file makes a broken stylesheet.
			lock (folder) {
				// Systems clean old files out of their temp folder, one by one, while the site still runs. Only the
				// missing ones are written then, because another theme may be reading the others.
				var written = folder.Assembly == theme.Assembly;

				folder.Assembly = null;

				this.logger.LogDebug("Extracting SCSS resources for {namespace} to {path}", theme.Namespace, tempRoot);
				Directory.CreateDirectory(tempRoot);

				var prefix = $"{theme.Namespace}.";
				var resourceNames = theme.Assembly.GetManifestResourceNames()
					.Where(name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
					.Where(name => name.EndsWith(".scss", StringComparison.OrdinalIgnoreCase));

				foreach (var resourceName in resourceNames) {
					var relativeName = resourceName.Substring(prefix.Length);
					var relativePath = this.GetRelativePathFromResource(relativeName);
					var outputPath = Path.Combine(tempRoot, relativePath);

					if (written && File.Exists(outputPath)) {
						continue;
					}

					Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

					var bytes = theme.Assembly.GetResource(resourceName);
					File.WriteAllBytes(outputPath, bytes);
				}

				folder.Assembly = theme.Assembly;

				return tempRoot;
			}
		}

		private String GetRelativePathFromResource(String resourceName) {
			var resourceParts = resourceName.Split('.', StringSplitOptions.RemoveEmptyEntries);

			if (resourceParts.Length < 2) {
				return resourceName;
			}

			var directories = resourceParts.Take(resourceParts.Length - 2);
			var fileName = $"{resourceParts[^2]}.{resourceParts[^1]}";

			if (directories.Any()) {
				return Path.Combine(Path.Combine(directories.ToArray()), fileName);
			}

			return fileName;
		}

		private sealed class ThemeFolder {
			/// <summary>
			/// The assembly whose files are in the folder, or <c>null</c> until they have all been written.
			/// </summary>
			public Assembly? Assembly { get; set; }
		}
	}
}
