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
		// From winerror.h, mapped to an HResult the normal way (HRESULT_FROM_WIN32:
		// 0x80070000 | the Win32 error code), the same as any other Win32 I/O error.
		private const int kErrorCloudFileProviderNotRunning = unchecked((int)0x8007016A); // ERROR_CLOUD_FILE_PROVIDER_NOT_RUNNING (362)
		private const int kErrorCloudFileProviderTerminated = unchecked((int)0x80070194); // "The cloud file provider exited unexpectedly." (404)

		public static bool IsCloudFileProviderUnavailable(Exception exception)
		{
			for (var e = exception; e != null; e = e.InnerException)
			{
				if (e.HResult == kErrorCloudFileProviderNotRunning || e.HResult == kErrorCloudFileProviderTerminated)
					return true;
			}

			return false;
		}
	}
}
