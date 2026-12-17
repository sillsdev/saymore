using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Moq;
using NUnit.Framework;
using SayMore.Properties;
using SayMore.UI.ComponentEditors;
using SayMore.Utilities;

namespace SayMoreTests.UI.ComponentEditors
{
	/// ----------------------------------------------------------------------------------------
	[TestFixture]
	[NonParallelizable]
	public class ComponentEditorTabPageTests
	{
		private Mock<IEditorProvider> _provider;
		private Panel _editorControl;
		private Label _label;

		/// ------------------------------------------------------------------------------------
		[SetUp]
		public void SetUp()
		{
			_label = new Label { Text = "Hello", Font = new Font(FontFamily.GenericSansSerif, 10f) };
			_editorControl = new Panel();
			_editorControl.Controls.Add(_label);

			_provider = new Mock<IEditorProvider>();
			_provider.SetupGet(p => p.Control).Returns(_editorControl);
			_provider.SetupGet(p => p.TabText).Returns("Test Editor");
			_provider.SetupGet(p => p.ImageKey).Returns((string)null);
		}

		/// ------------------------------------------------------------------------------------
		[TearDown]
		public void TearDown()
		{
			Settings.Default.UITextScale = 100;
		}

		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void SetProvider_ScaleNotAt100Percent_ScalesEditorControlFont()
		{
			Settings.Default.UITextScale = 200;
			var origSize = _label.Font.Size;

			using (new ComponentEditorTabPage(_provider.Object, Color.Black))
			{
				Assert.Greater(_label.Font.Size, origSize);
			}
		}

		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void ScaleUIFont_HostContainsAlreadyCreatedTabPage_RescalesEditorControlFontLive()
		{
			Settings.Default.UITextScale = 100;

			using (var host = new TabControl())
			using (var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black))
			{
				host.Controls.Add(tabPage);
				var sizeAt100Percent = _label.Font.Size;

				Settings.Default.UITextScale = 300;
				host.ScaleUIFont();

				Assert.Greater(_label.Font.Size, sizeAt100Percent);
			}
		}

		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Dispose_TabPageDisposed_NoLongerRespondsToScaleChanged()
		{
			Settings.Default.UITextScale = 100;

			var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black);
			tabPage.Dispose();

			Assert.DoesNotThrow(() =>
			{
				Settings.Default.UITextScale = 300;
				UITextScaler.NotifyScaleChanged();
			});
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// A page whose EditorProvider.Control has no other owner -- e.g. one created fresh for
		/// a single selection, as SayMore.UI.Overview.ProjectDocsScreen does -- is simply disposed
		/// directly: its editor Control goes down with it, same as any other child control.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Dispose_PageDisposedWithoutDetachingEditorControl_DisposesEditorControl()
		{
			var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black);

			tabPage.Dispose();

			Assert.IsTrue(_editorControl.IsDisposed,
				"Disposing a page whose editor control was never detached must dispose that control too.");
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// EditorProvider.Control can be a long-lived instance owned by FileType's own editor
		/// cache, reused across element selections -- not owned by this TabPage. A caller that
		/// detaches it first (see ComponentEditorsTabControl.MakeAppropriateEditorsVisible) keeps
		/// it valid for its next host, even after this page disposes.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Dispose_PageDisposedAfterDetachingEditorControl_DoesNotDisposeEditorControl()
		{
			var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black);

			tabPage.DetachEditorControl();
			tabPage.Dispose();

			Assert.IsFalse(_editorControl.IsDisposed,
				"Disposing a page after detaching its editor control must not dispose that control.");
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// A disposed page's HandleEditorTextChanged must not still be wired to its (possibly
		/// still-live, possibly reused) EditorProvider.TabTextChanged -- otherwise a later text
		/// change on that provider would try to set Text on this already-disposed page.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void Dispose_PageDisposed_NoLongerRespondsToProvidersTabTextChanged()
		{
			var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black);
			tabPage.Dispose();

			Assert.DoesNotThrow(() => _provider.Raise(p => p.TabTextChanged += null, "New Text"));
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// TabPage derives from Panel, so it's already reached by the generic recursive switch's
		/// Panel case whenever its own ancestor is traversable -- confirms that removing this
		/// class's own direct UITextScaler.ScaleChanged subscription doesn't lose that reach.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		[Test, Apartment(ApartmentState.STA)]
		public void ScaleUIFont_HostContainsTabPage_ScalesEditorControlFont()
		{
			Settings.Default.UITextScale = 100;

			using (var host = new TabControl())
			using (var tabPage = new ComponentEditorTabPage(_provider.Object, Color.Black))
			{
				host.Controls.Add(tabPage);
				var originalSize = _label.Font.Size;

				Settings.Default.UITextScale = 200;
				host.ScaleUIFont();

				Assert.Greater(_label.Font.Size, originalSize);
			}
		}

	}
}
