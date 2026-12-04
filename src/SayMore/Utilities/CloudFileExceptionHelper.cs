using System;

namespace SayMore.Utilities
{
	/// <summary>
	/// Detects I/O failures caused by the Windows Cloud Files API, which arise when a
	/// cloud-synced placeholder file (e.g. from OneDrive or Dropbox) can't be read
	/// because the provider that owns it isn't currently running to hydrate it.
	/// </summary>
	public static class CloudFileExceptionHelper
	{
		// From winerror.h. Unlike most Win32 error codes, these are defined with the
		// high bit set, so they double directly as the HResult a .NET exception reports.
		private const int kErrorCloudFileProviderNotRunning = unchecked((int)0x8000000A);

		public static bool IsCloudFileProviderUnavailable(Exception exception)
		{
			for (var e = exception; e != null; e = e.InnerException)
			{
				if (e.HResult == kErrorCloudFileProviderNotRunning)
					return true;
			}

			return false;
		}
	}
}
