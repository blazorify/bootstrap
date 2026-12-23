using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Blazorify.Bootstrap;
using Blazorify.Sass;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Microsoft.AspNetCore.Builder {
	public static class MapThemeEndpointExtension {
		/// <summary>
		/// Registers middleware to dynamically serve embedded CSS theme files.
		/// Maps requests to the route pattern "/_blazorify/bootstrap/{themeName}.css"
		/// and serves the corresponding theme based on the theme name provided in the URL.
		/// </summary>
		/// <param name="app">
		/// The <see cref="IApplicationBuilder"/> used to configure the middleware pipeline.
		/// </param>
		/// <returns>
		/// Returns the configured <see cref="IApplicationBuilder"/> to allow for further method chaining.
		/// </returns>
		public static IApplicationBuilder MapThemeEndpoint(this IApplicationBuilder app) {
			var stylesheets = new ConcurrentDictionary<String, Lazy<Task<String>>>();

			// Use middleware to handle the custom theme route
			app.Use(async (context, next) => {
				var path = context.Request.Path.Value;

				// Check if the path matches the theme route
				if (path != null && path.StartsWith("/_blazorify/bootstrap/") && path.EndsWith(".css")) {
					var themeName = Path.GetFileNameWithoutExtension(path);

					// Ensure theme name is not empty or null
					ArgumentException.ThrowIfNullOrWhiteSpace(themeName);

					var themeFileManager = context.RequestServices.GetRequiredService<ResourceFileManager>();
					var sassCompiler = context.RequestServices.GetRequiredService<SassCompiler>();
					var optionsAccessor = context.RequestServices.GetRequiredService<IOptions<BootstrapOptions>>();
					var loggerFactory = context.RequestServices.GetRequiredService<ILoggerFactory>();

					var logger = loggerFactory.CreateLogger($"Blazorify.Bootstrap.MapThemeEndpoint");

					try {
						var options = optionsAccessor.Value;

						if (options.Themes.TryGetValue(themeName, out var theme)) {
							// The first request prepares the theme and the ones that come meanwhile wait for it.
							var stylesheet = stylesheets.GetOrAdd(themeName, _ => new Lazy<Task<String>>(
								() => Task.Run(() => CompileTheme(themeName, theme, options, themeFileManager, sassCompiler))
							));

							String css;

							try {
								css = await stylesheet.Value;
							} catch {
								// Only this attempt is dropped, so the next request tries again.
								stylesheets.TryRemove(KeyValuePair.Create(themeName, stylesheet));

								throw;
							}

							context.Response.StatusCode = StatusCodes.Status200OK;
							context.Response.Headers["Content-Type"] = "text/css";

							await context.Response.WriteAsync(css);
						} else {
							logger.LogInformation("Theme '{themeName}' not found", themeName);

							context.Response.StatusCode = StatusCodes.Status404NotFound;
							await context.Response.WriteAsync("Not found");
						}
					} catch (Exception ex) {
						logger.LogError(ex, ex.Message);

						context.Response.StatusCode = StatusCodes.Status500InternalServerError;
						await context.Response.WriteAsync(ex.Message);
					}

					return;
				}

				// Call the next middleware in the pipeline as route doesn't match
				await next.Invoke();
			});

			return app;
		}

		private static String CompileTheme(
			String themeName,
			BootstrapThemeOptions theme,
			BootstrapOptions options,
			ResourceFileManager themeFileManager,
			SassCompiler sassCompiler
		) {
			var includePaths = new List<String>();
			var themeRoot = themeFileManager.EnsureThemeOnDisk(theme);

			includePaths.Add(themeRoot);

			if (options.Themes.TryGetValue("bootstrap", out var bootstrapTheme)) {
				var bootstrapRoot = themeFileManager.EnsureThemeOnDisk(bootstrapTheme);

				if (!includePaths.Exists(path => path.Equals(bootstrapRoot, StringComparison.OrdinalIgnoreCase))) {
					includePaths.Add(bootstrapRoot);
				}
			}

			var entryPath = Path.Combine(themeRoot, "index.scss");

			if (!File.Exists(entryPath)) {
				throw new FileNotFoundException($"Entry file '{entryPath}' was not found for theme '{themeName}'.");
			}

			var scssContent = File.ReadAllText(entryPath);
			var compilationOptions = new SassCompilerOptions {
				IncludePaths = includePaths,
			};

			var css = sassCompiler.Compile(scssContent, compilationOptions);

			if (String.IsNullOrWhiteSpace(css)) {
				throw new InvalidOperationException($"Theme '{themeName}' compiled to an empty stylesheet.");
			}

			return css;
		}
	}
}
