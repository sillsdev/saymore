using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows.Forms;
using L10NSharp;
using NUnit.Framework;
using SIL.Reflection;
using SIL.TestUtilities;
using SayMore;
using SayMore.Model;
using SayMore.Model.Files;
using SayMore.Model.Files.DataGathering;
using SayMore.UI.ComponentEditors;

namespace SayMoreTests.UI.ComponentEditors
{
	/// ----------------------------------------------------------------------------------------
	/// <summary>
	/// SP-2397: switching from one session to another must not lose the Access combo's
	/// populated standard-choices list (regression coverage for the bug where it reverted to
	/// a free-text box on every session switch after the first).
	/// </summary>
	/// ----------------------------------------------------------------------------------------
	[TestFixture]
	[NonParallelizable]
	public class SessionBasicEditorTests
	{
		private TemporaryFolder _parentFolder;
		private AutoCompleteValueGatherer _autoCompleteProvider;
		private FieldGatherer _fieldGatherer;
		private int _nextSessionFileIndex;
		private TemporaryFolder _l10nFolder;
		private ILocalizationManager _ownSayMoreLocalizationManager;
		private const string kL10nSettingsFolderName = "SayMoreTests.SessionBasicEditorTests.l10n";

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// Constructing a real SessionBasicEditor (see CreateEditor) unconditionally reaches
		/// GenreDefinition.GetLocalizedName -> LocalizationManager.GetDynamicString("SayMore", ...)
		/// via AutoCompleteHelper.SetAutoCompleteProvider's synchronous initial callback. Other
		/// fixtures in the shared test process (e.g. ProjectTests, which builds and disposes a
		/// real ApplicationContainer in its own per-test TearDown) can leave the shared "SayMore"
		/// L10NSharp registration disposed or entirely absent, so this fixture owns a throwaway
		/// one backed only by its own TemporaryFolder rather than depending on that ambient,
		/// other-fixture-owned global state.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[OneTimeSetUp]
		public void FixtureSetup()
		{
			LocalizationManager.StrictInitializationMode = false;
			LocalizationManager.ForgetDisposedManagers();

			// LocalizationManager.Create silently returns the existing manager instead of
			// throwing when "SayMore" is already live, so creating unconditionally here risks
			// later disposing a manager some other fixture still owns. Probe first: if
			// GetDynamicString succeeds, a live one already exists (owned elsewhere) and nothing
			// further is needed; only on the "not registered" ArgumentException is one of our
			// own created, owned, and cleaned up below.
			try
			{
				LocalizationManager.GetDynamicString("SayMore", "~SP2397Probe~", "x", null);
			}
			catch (ArgumentException)
			{
				_l10nFolder = new TemporaryFolder("sessionBasicEditorAccessComboTestL10n");
				_ownSayMoreLocalizationManager = LocalizationManager.Create("en", "SayMore", "SayMore",
					"1.0.0.0", _l10nFolder.Path, kL10nSettingsFolderName, new[] {"SayMore"});
			}
		}

		/// ------------------------------------------------------------------------------------
		[OneTimeTearDown]
		public void FixtureTearDown()
		{
			_ownSayMoreLocalizationManager?.Dispose();
			_ownSayMoreLocalizationManager = null;
			_l10nFolder?.Dispose();
			_l10nFolder = null;

			// LocalizationManager.Create writes its working files under LocalApplicationData,
			// not under the installed-files folder given to it (that one is only scanned for
			// pre-existing translations); clean that up too so no trace is left on the machine.
			var writtenFolder = Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				kL10nSettingsFolderName);
			if (Directory.Exists(writtenFolder))
				Directory.Delete(writtenFolder, true);
		}

		/// ------------------------------------------------------------------------------------
		[SetUp]
		public void Setup()
		{
			_parentFolder = new TemporaryFolder("sessionBasicEditorAccessComboTest");
			var fileTypes = new[] { CreateSessionFileType() };
			_autoCompleteProvider = new AutoCompleteValueGatherer(_parentFolder.Path, fileTypes,
				(parentElement, path) => null);
			_fieldGatherer = new FieldGatherer(_parentFolder.Path, fileTypes, path => null);

			// SP-2397's bug only shows up once a real access protocol (with its own standard
			// choices) is selected for the project, so Program.CurrentProject must return one.
			// AILLA is a real protocol bundled in SIL.Archiving, with real standard choices
			// ("Level 1".."Level 4"), so AccessProtocols.LoadStandardAndCustom() finds it without
			// any test-only fake data.
			var project = new Project(_parentFolder.Combine("proj", "proj." + Project.ProjectSettingsFileExtension),
				null, null) {AccessProtocol = "AILLA"};

			// Program.CurrentProject is a read-only computed property backed by the private
			// static Program._projectContext field; there's no public seam to set it. Building
			// a real ProjectContext (as AppSmokeTests does) means standing up the whole Autofac
			// container and project window, which is exactly the dialog/UI-harness weight this
			// test is trying to avoid, so instead a ProjectContext is created without running its
			// constructor and only its Project backing field is populated.
			var projectContext = (ProjectContext)FormatterServices.GetUninitializedObject(typeof(ProjectContext));
			ReflectionHelper.SetField(projectContext, "<Project>k__BackingField", project);
			ReflectionHelper.SetField(typeof(Program), "_projectContext", projectContext);
		}

		/// ------------------------------------------------------------------------------------
		[TearDown]
		public void TearDown()
		{
			ReflectionHelper.SetField(typeof(Program), "_projectContext", null);
			_fieldGatherer?.Dispose();
			_fieldGatherer = null;
			_autoCompleteProvider?.Dispose();
			_autoCompleteProvider = null;
			_parentFolder.Dispose();
			_parentFolder = null;
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// A real SessionFileType, not FileType.Create's generic placeholder, is required here:
		/// FileType's default GetIsCustomFieldId treats any field not in FactoryFields as custom,
		/// and only SessionFileType's FactoryFields declares kAccessFieldName as a real field, so
		/// only it round-trips "access" through Save/Load under its own plain field name instead
		/// of being silently reloaded as "custom_access".
		/// </summary>
		/// ------------------------------------------------------------------------------------
		private static SessionFileType CreateSessionFileType()
		{
			return new SessionFileType(null, null, null);
		}

		/// ------------------------------------------------------------------------------------
		private ComponentFile CreateSessionFileWithAccessCode(string accessCode)
		{
			// Unlike a media file, a .session file is its own metadata file (no ".meta"
			// sidecar -- see SessionFileType.GetMetaFilePath), so it must not be pre-created
			// with placeholder content: the constructor would try to load that path as XML.
			var fileName = $"session{_nextSessionFileIndex++}.session";
			var path = _parentFolder.Combine(fileName);

			var fileTypes = new[] { CreateSessionFileType() };
			var file = new ComponentFile(null, path, fileTypes, new ComponentRole[] { },
				new XmlFileSerializer(null), null, null, null);
			file.SetStringValue(SessionFileType.kAccessFieldName, accessCode);
			file.Save();
			return file;
		}

		/// ------------------------------------------------------------------------------------
		private SessionBasicEditor CreateEditor(ComponentFile file)
		{
			return new SessionBasicEditor(file, "Session", _autoCompleteProvider, _fieldGatherer,
				new PersonInformant());
		}

		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Activated_SwitchedToAnotherSessionWithoutVisitingProjectTab_AccessComboStaysPopulatedWithNewSessionsValue()
		{
			using (var fileA = CreateSessionFileWithAccessCode("Level 2"))
			using (var editor = CreateEditor(fileA))
			{
				editor.Activated();

				var access = (ComboBox) ReflectionHelper.GetField(editor, "_access");
				Assert.AreEqual(ComboBoxStyle.DropDownList, access.DropDownStyle,
					"Session A's activation must populate the Access combo as a dropdown of the " +
					"project's standard choices, not a free-text box.");
				Assert.AreEqual("Level 2", access.SelectedValue,
					"The dropdown must show session A's own stored access code selected.");

				using (var fileB = CreateSessionFileWithAccessCode("Level 3"))
				{
					editor.SetComponentFile(fileB);
					editor.Activated();

					Assert.AreEqual(ComboBoxStyle.DropDownList, access.DropDownStyle,
						"Switching to another session must not revert the Access combo back to a " +
						"free-text box.");
					Assert.AreEqual("Level 3", access.SelectedValue,
						"Switching sessions must refresh the dropdown's selected value to the " +
						"new session's own stored access code.");
				}
			}
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// Rebuilding the Access combo's DataSource and selection (in SetAccessCodeListAndValue)
		/// must not itself look like a user edit: BindingHelper hooks a ComboBox's save handler
		/// based on its DropDownStyle at bind time, and a session switch changes that style (from
		/// the previous session's possibly-stale DropDownList/DropDown) before the rebuild runs,
		/// so without suppressing it, assigning DataSource/SelectedItem below fires that stale
		/// handler and writes to the file merely because the user browsed to the session.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Activated_SwitchedToAnotherSessionWithoutVisitingProjectTab_DoesNotWriteAccessValueAsASideEffect()
		{
			using (var fileA = CreateSessionFileWithAccessCode("Level 2"))
			using (var editor = CreateEditor(fileA))
			{
				editor.Activated();

				using (var fileB = CreateSessionFileWithAccessCode("Level 3"))
				{
					var accessChanges = new List<(object oldValue, object newValue)>();
					ComponentFile.ValueChangedHandler handler = (file, fieldId, oldValue, newValue) =>
					{
						if (fieldId == SessionFileType.kAccessFieldName)
							accessChanges.Add((oldValue, newValue));
					};
					fileB.MetadataValueChanged += handler;
					try
					{
						editor.SetComponentFile(fileB);
						editor.Activated();
					}
					finally
					{
						fileB.MetadataValueChanged -= handler;
					}

					Assert.IsEmpty(accessChanges,
						"Merely switching to a session must not write its own already-correct " +
						"stored access value back to its file -- found: " +
						string.Join(", ", accessChanges.ConvertAll(c => $"{c.oldValue}->{c.newValue}")));
				}
			}
		}
	}
}
