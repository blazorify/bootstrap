using System;
using System.IO;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// The temporary folder of one running site. Its name is random and only the site's own user can read it, so
	/// sites on one machine never share files. It is made when it is first needed and deleted when the site stops.
	/// </summary>
	internal sealed class SiteFolder : IDisposable {
		private readonly Object gate = new();
		private DirectoryInfo? folder;

		public String Path {
			get {
				lock (this.gate) {
					this.folder ??= Directory.CreateTempSubdirectory("blazorify-bootstrap-");

					return this.folder.FullName;
				}
			}
		}

		public void Dispose() {
			lock (this.gate) {
				try {
					this.folder?.Delete(recursive: true);
				} catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) {
					// What is left is only a copy of the theme files, and nothing reads it again.
				}
			}
		}
	}
}
