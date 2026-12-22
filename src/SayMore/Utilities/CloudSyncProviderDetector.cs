using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SayMore.Utilities
{
	/// <summary>
	/// Best-effort detection of which cloud-sync service (OneDrive, Dropbox, Google Drive,
	/// etc.) owns a given folder, by reading the sync roots Windows Explorer's Cloud Files
	/// API keeps in the registry. Every provider that integrates with that API (so that
	/// File Explorer can show sync-status overlay icons) registers its synced folders
	/// there, whether or not the provider's own process is currently running, which is
	/// exactly the situation this is meant to help explain to the user.
	/// </summary>
	/// <remarks>
	/// Detection is strictly advisory: it never throws. Any failure - an unexpected
	/// registry layout, a provider that doesn't use this API, access being denied, etc. -
	/// results in a null return value instead.
	/// </remarks>
	public static class CloudSyncProviderDetector
	{
		private const string SyncRootManagerKeyPath =
			@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\SyncRootManager";

		/// <summary>
		/// Returns the display name of the cloud-sync provider (e.g. "OneDrive", "Dropbox")
		/// whose registered sync root contains <paramref name="path"/>, or null if none is
		/// found or detection isn't possible.
		/// </summary>
		public static string TryDetectProvider(string path)
		{
			try
			{
				return TryDetectProviderUnsafe(path);
			}
			catch
			{
				return null;
			}
		}

		private static string TryDetectProviderUnsafe(string path)
		{
			if (string.IsNullOrEmpty(path))
				return null;

			var fullPath = Path.GetFullPath(path);

			using (var syncRootManagerKey = Registry.LocalMachine.OpenSubKey(SyncRootManagerKeyPath))
			{
				if (syncRootManagerKey == null)
					return null;

				// Prefer the longest matching sync root path, in case one provider's root
				// happens to be nested inside another's (e.g. a secondary account folder
				// inside a primary one).
				string bestProviderName = null;
				var bestRootLength = -1;

				foreach (var syncRootName in syncRootManagerKey.GetSubKeyNames())
				{
					var rootLength = GetMatchingRootLength(syncRootManagerKey, syncRootName, fullPath);
					if (rootLength > bestRootLength)
					{
						var providerName = TryGetProviderDisplayName(syncRootManagerKey, syncRootName);
						if (providerName != null)
						{
							bestProviderName = providerName;
							bestRootLength = rootLength;
						}
					}
				}

				return bestProviderName;
			}
		}

		/// <summary>
		/// Returns the length of this sync root's path if <paramref name="fullPath"/> is
		/// under it, or -1 if it isn't (or the entry can't be read).
		/// </summary>
		private static int GetMatchingRootLength(RegistryKey syncRootManagerKey, string syncRootName, string fullPath)
		{
			try
			{
				using (var syncRootKey = syncRootManagerKey.OpenSubKey(syncRootName))
				using (var userSyncRootsKey = syncRootKey?.OpenSubKey("UserSyncRoots"))
				{
					if (userSyncRootsKey == null)
						return -1;

					foreach (var valueName in userSyncRootsKey.GetValueNames())
					{
						if (userSyncRootsKey.GetValue(valueName) is string syncRootPath &&
							IsPathUnderRoot(fullPath, syncRootPath))
						{
							return syncRootPath.TrimEnd('\\', '/').Length;
						}
					}
				}
			}
			catch
			{
				// One malformed or inaccessible sync root entry shouldn't stop us from
				// checking the rest.
			}

			return -1;
		}

		private static bool IsPathUnderRoot(string fullPath, string syncRootPath)
		{
			if (string.IsNullOrEmpty(syncRootPath))
				return false;

			var normalizedRoot = syncRootPath.TrimEnd('\\', '/');
			return fullPath.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase) ||
				fullPath.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
		}

		private static string TryGetProviderDisplayName(RegistryKey syncRootManagerKey, string syncRootName)
		{
			try
			{
				using (var syncRootKey = syncRootManagerKey.OpenSubKey(syncRootName))
				{
					if (syncRootKey?.GetValue("DisplayNameResource") is string displayNameResource &&
						!string.IsNullOrEmpty(displayNameResource))
					{
						// Usually a plain string (observed for both OneDrive and Dropbox),
						// but documented as potentially being an indirect MUI resource
						// reference like "@%ProgramFiles%\Foo\foo.dll,-1234".
						return displayNameResource.StartsWith("@")
							? TryResolveIndirectString(displayNameResource) ?? FallbackProviderName(syncRootName)
							: displayNameResource;
					}
				}
			}
			catch
			{
				// Fall through to the key-name-based fallback below.
			}

			return FallbackProviderName(syncRootName);
		}

		/// <summary>
		/// Sync root key names are documented as "&lt;ProviderId&gt;!&lt;SID&gt;!&lt;account-specific suffix&gt;".
		/// Used only when DisplayNameResource is missing or can't be resolved.
		/// </summary>
		private static string FallbackProviderName(string syncRootName)
		{
			var bangIndex = syncRootName.IndexOf('!');
			return bangIndex > 0 ? syncRootName.Substring(0, bangIndex) : null;
		}

		private static string TryResolveIndirectString(string indirectString)
		{
			try
			{
				var buffer = new StringBuilder(512);
				return NativeMethods.SHLoadIndirectString(indirectString, buffer, buffer.Capacity, IntPtr.Zero) == 0
					? buffer.ToString()
					: null;
			}
			catch
			{
				return null;
			}
		}

		private static class NativeMethods
		{
			[DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
			public static extern int SHLoadIndirectString(string pszSource, StringBuilder pszOutBuf,
				int cchOutBuf, IntPtr ppvReserved);
		}
	}
}
