using System;
using System.IO;
using NUnit.Framework;
using SayMore.Utilities;

namespace SayMoreTests.Utilities
{
	[TestFixture]
	public class CloudFileExceptionHelperTests
	{
		/// ------------------------------------------------------------------------------------
		[Test]
		public void IsCloudFileProviderUnavailable_HResultMatchesCloudFileProviderNotRunning_ReturnsTrue()
		{
			var exception = new IOException("The cloud file provider is not running.");
			SetHResult(exception, unchecked((int)0x8007016A));

			Assert.IsTrue(CloudFileExceptionHelper.IsCloudFileProviderUnavailable(exception));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void IsCloudFileProviderUnavailable_HResultMatchesCloudFileProviderTerminated_ReturnsTrue()
		{
			var exception = new IOException("The cloud file provider exited unexpectedly.");
			SetHResult(exception, unchecked((int)0x80070194));

			Assert.IsTrue(CloudFileExceptionHelper.IsCloudFileProviderUnavailable(exception));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void IsCloudFileProviderUnavailable_UnrelatedIOException_ReturnsFalse()
		{
			var exception = new IOException("Could not find file 'C:\\foo.xml'.");
			SetHResult(exception, unchecked((int)0x80070002)); // ERROR_FILE_NOT_FOUND

			Assert.IsFalse(CloudFileExceptionHelper.IsCloudFileProviderUnavailable(exception));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void IsCloudFileProviderUnavailable_MatchingHResultOnInnerException_ReturnsTrue()
		{
			var inner = new IOException("The cloud file provider is not running.");
			SetHResult(inner, unchecked((int)0x8007016A));
			var outer = new InvalidOperationException("Failed to load project.", inner);

			Assert.IsTrue(CloudFileExceptionHelper.IsCloudFileProviderUnavailable(outer));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void IsCloudFileProviderUnavailable_NoMatchAnywhereInChain_ReturnsFalse()
		{
			var inner = new IOException("Disk full.");
			SetHResult(inner, unchecked((int)0x80070070)); // ERROR_DISK_FULL
			var outer = new InvalidOperationException("Failed to load project.", inner);

			Assert.IsFalse(CloudFileExceptionHelper.IsCloudFileProviderUnavailable(outer));
		}

		/// ------------------------------------------------------------------------------------
		private static void SetHResult(Exception exception, int hResult)
		{
			// HResult's setter is protected, so tests need reflection to simulate the
			// value the runtime would have assigned when the exception came from a Win32 I/O failure.
			typeof(Exception).GetProperty(nameof(Exception.HResult))
				.SetValue(exception, hResult);
		}
	}
}
