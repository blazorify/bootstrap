using System.Collections.Concurrent;
using System.IO;
using System.Linq;

namespace System.Reflection {
	public static class AssemblyExtensions {
		// Requests read this at the same time, the first ones included.
		private static readonly ConcurrentDictionary<Assembly, String[]> AssemblyResourceNames = new();

		private static String[] GetResourceNames(this Assembly assembly) {
			return AssemblyResourceNames.GetOrAdd(assembly, key => key.GetManifestResourceNames());
		}

		public static Boolean ResourceExists(this Assembly assembly, String resourceName) {
			return assembly.GetResourceNames().Any(name => name.Equals(resourceName, StringComparison.OrdinalIgnoreCase));
		}

		public static Byte[] GetResource(this Assembly assembly, String resourceName) {
			var resourceNameNormalized = assembly.GetResourceNames().FirstOrDefault(
				name => name.Equals(resourceName, StringComparison.OrdinalIgnoreCase)
			);

			if (String.IsNullOrEmpty(resourceNameNormalized)) {
				throw new FileNotFoundException($"Resource '{resourceName}' was not found in the assembly '{assembly.FullName}'.");
			}

			using (var stream = assembly.GetManifestResourceStream(resourceNameNormalized)) {
				if (stream == null) {
					throw new FileNotFoundException($"Resource '{resourceName}' was not found in the assembly '{assembly.FullName}'.");
				}

				using (var memory = new MemoryStream()) {
					stream.CopyTo(memory);

					return memory.ToArray();
				}
			}
		}

		public static String GetResourceAsText(this Assembly assembly, String resourceName) {
			var resourceNameNormalized = assembly.GetResourceNames().FirstOrDefault(
				name => name.Equals(resourceName, StringComparison.OrdinalIgnoreCase)
			);

			if (String.IsNullOrEmpty(resourceNameNormalized)) {
				throw new FileNotFoundException($"Resource '{resourceName}' was not found in the assembly '{assembly.FullName}'.");
			}

			using (var stream = assembly.GetManifestResourceStream(resourceNameNormalized)) {
				if (stream == null) {
					throw new FileNotFoundException($"Resource '{resourceName}' was not found in the assembly '{assembly.FullName}'.");
				}

				using (var reader = new StreamReader(stream)) {
					return reader.ReadToEnd();
				}
			}
		}
	}
}
