using System.IO;
using NUnit.Framework;
using SayMore.UI.ProjectChoosingAndCreating;
using SIL.TestUtilities;

namespace SayMoreTests.ProjectChoosingAndCreating
{
	/// ----------------------------------------------------------------------------------------
	[TestFixture]
	public class WelcomeDialogTests
	{
		private WelcomeDialogViewModel _viewModel;

		/// ------------------------------------------------------------------------------------
		[SetUp]
		public void TestSetup()
		{
			_viewModel = new WelcomeDialogViewModel();
			SIL.Reporting.ErrorReport.IsOkToInteractWithUser = false;
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void SetRequestedPath_SetsIsNewProjectAndComputedPath()
		{
			using (var parent = new TemporaryFolder("WelcomeDialogTests_SetRequestedPath"))
			{
				_viewModel.SetRequestedPath(parent.Path, "newkid");
				Assert.That(_viewModel.IsNewProject, Is.True);
				Assert.That(_viewModel.ProjectSettingsFilePath,
					Is.EqualTo(Path.Combine(parent.Path, "newkid", "newkid.sprj")));
			}
		}

		/// ------------------------------------------------------------------------------------
		[Test]
		public void ProjectSettingsFilePath_SetDirectly_IsNewProjectIsFalse()
		{
			_viewModel.ProjectSettingsFilePath = @"C:\some\existing\project.sprj";
			Assert.That(_viewModel.IsNewProject, Is.False);
		}

		/* Why is all this commented out? At the moment, the dialog doesn't do much...
		 * it just stores the requested location of the project to open or create
		 *
		 */

//		[Test]
//		public void CreateNewProject_NonExistentFolder_Created()
//		{
//			using (var tmpFolder = new TemporaryFolder("basketball"))
//			{
//				var prjFolder = Path.Combine(tmpFolder.Path, "sonics");
//				Assert.IsTrue(_viewModel.SetRequestedPath(tmpFolder.Path, "sonics"));
//				Assert.IsTrue(Directory.Exists(prjFolder));
//			}
//		}
//
//		/// ------------------------------------------------------------------------------------
//		[Test]
//		public void ProjectSettingsFilePath_AfterCreating_IsCorrect()
//		{
//			using (var tmpFolder = new TemporaryFolder("basketball"))
//			{
//				Assert.IsTrue(_viewModel.SetRequestedPath(tmpFolder.Path, "sonics"));
//				Assert.AreEqual(tmpFolder.Combine("sonics", "sonics.sprj"),
//				                _viewModel.ProjectSettingsFilePath);
//			}
//		}

		//	NB: Dave, is is worth it to make it possible to create on top of an existing folder?
		// seems like a a lot of work/testing for unclear benefit
//		[Test]
//		public void CreateNewProject_ExistingEmptyFolder_True()
//		{
//			using (var tmpFolder = new TemporaryFolder("tennis1"))
//			{
//				NewProjectDlgViewModel newProjectInfo = tmpFolder.Path;
//				Assert.IsTrue(_viewModel.CreateNewProject(newProjectInfo, newProjectInfo.ParentFolderPathForNewProject));
//			}
//		}

//		/// ------------------------------------------------------------------------------------
//		[Test]
//		public void CreateNewProject_ExistingEmptyFolder_ProjectPath_IsCorrect()
//		{
//			using (var tmpFolder = new TemporaryFolder("tennis3"))
//			{
//				NewProjectDlgViewModel newProjectInfo = tmpFolder.Path;
//				Assert.IsTrue(_viewModel.CreateNewProject(newProjectInfo, newProjectInfo.ParentFolderPathForNewProject));
//				Assert.AreEqual(Path.Combine(tmpFolder.Path, "tennis3.sprj"),
//					_viewModel.ProjectSettingsFilePath);
//			}
//		}

//		/// ------------------------------------------------------------------------------------
//		[Test]
//		public void CreateNewProject_FolderAlreadyExists_False()
//		{
//			using (new SIL.Reporting.ErrorReport.NonFatalErrorReportExpected())
//			{
//				using (var parent = new TemporaryFolder("basketball"))
//				{
//					using (var projectFolder = new TemporaryFolder(parent, "sonics"))
//					{
//						Assert.IsFalse(_viewModel.SetRequestedPath(parent.Path, "sonics"));
//					}
//				}
//			}
//		}
//
//		/// ------------------------------------------------------------------------------------
//		[Test]
//		public void CreateNewProject_FolderAlreadyContainsProject_ProjectPath_Null()
//		{
//			using (new SIL.Reporting.ErrorReport.NonFatalErrorReportExpected())
//			using (var parent = new TemporaryFolder("basketball"))
//			{
//				using (var projectFolder = new TemporaryFolder(parent,"sonics"))
//				{
//					_viewModel.SetRequestedPath(parent.Path, "sonics");
//					Assert.IsNull(_viewModel.ProjectSettingsFilePath);
//				}
//			}
//		}

	}
}