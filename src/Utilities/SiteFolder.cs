using System;
using System.IO;

namespace Blazorify.Bootstrap {
	/// <summary>
	/// The temporary folder of one running site. Its name is random and only the site's own user can read it, so
	/// sites on one machine never share files. It is made when it is first needed, and again when the system has
	/// cleaned it away, and deleted when the site stops.
	/// </summary>
	internal sealed class SiteFolder : IDisposable {
		private readonly Object gate = new();
		private DirectoryInfo? folder;

		public String Path {
			get {
				lock (this.gate) {
					if (this.folder == null || !Directory.Exists(this.folder.FullName)) {
						// A new name each time: the old one has been in plain sight, and another user could take it.
						this.folder = Directory.CreateTempSubdirectory("blazorify-bootstrap-");
					}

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
