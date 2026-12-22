using System;
using System.IO;
using NUnit.Framework;
using SayMore.Utilities;

namespace SayMoreTests.Utilities
{
	/// <summary>
	/// These tests exercise the real registry on the machine they run on, rather than a
	/// mock, because the whole point of this detector is to cope with whatever cloud-sync
	/// clients happen to be registered there. The fail-safe cases (no match, bad input)
	/// are environment-independent; the "finds a real provider" cases are tagged
	/// SkipOnCI since they depend on OneDrive/Dropbox/etc. actually being installed.
	/// </summary>
	[TestFixture]
	public class CloudSyncProviderDetectorTests
	{
		/// ------------------------------------------------------------------------------------
		[Test]
		public void TryDetectProvider_NullPath_ReturnsNull()
		{
			Assert.IsNull(CloudSyncProviderDetector.TryDetectProvider(null));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void TryDetectProvider_EmptyPath_ReturnsNull()
		{
			Assert.IsNull(CloudSyncProviderDetector.TryDetectProvider(""));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void TryDetectProvider_PathNotUnderAnyRegisteredSyncRoot_ReturnsNull()
		{
			var localPath = Path.Combine(Path.GetTempPath(), "CloudSyncProviderDetectorTests_" + Guid.NewGuid());
			Assert.IsNull(CloudSyncProviderDetector.TryDetectProvider(localPath));
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		[Category("SkipOnCI")]
		public void TryDetectProvider_PathUnderOneDriveFolder_ReturnsOneDriveProviderName()
		{
			var oneDriveRoot = Environment.GetEnvironmentVariable("OneDrive");
			if (oneDriveRoot == null)
				Assert.Ignore("No OneDrive folder is configured on this machine.");

			var projectPath = Path.Combine(oneDriveRoot, "SomeProject", "SomeProject.sprj");

			var provider = CloudSyncProviderDetector.TryDetectProvider(projectPath);

			StringAssert.Contains("OneDrive", provider);
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		[Category("SkipOnCI")]
		public void TryDetectProvider_PathUnderDropboxFolder_ReturnsDropboxProviderName()
		{
			var dropboxRoot = Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Dropbox");
			if (!Directory.Exists(dropboxRoot))
				Assert.Ignore("No Dropbox folder is configured on this machine.");

			var projectPath = Path.Combine(dropboxRoot, "SomeProject", "SomeProject.sprj");

			var provider = CloudSyncProviderDetector.TryDetectProvider(projectPath);

			StringAssert.Contains("Dropbox", provider);
		}
	}
}
