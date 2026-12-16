using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SayMore.Utilities;
using SIL.Windows.Forms.Extensions;

namespace SayMore.UI.ComponentEditors
{
	/// ----------------------------------------------------------------------------------------
	public class ComponentEditorsTabControl : TabControl, IUiScalable
	{
		public string ProviderKey { get; private set; }
		public IEnumerable<IEditorProvider> EditorProviders { get; }

		private readonly Color _componentEditorBackColor;
		private readonly Color _componentEditorBorderColor;

		/// ------------------------------------------------------------------------------------
		public ComponentEditorsTabControl(string providerKey, ImageList imgList,
			IEnumerable<IEditorProvider> editorProviders, Color componentEditorBackColor,
			Color componentEditorBorderColor)
		{
			ImageList = imgList;
			Font = Program.ScaledDialogFont;
			Dock = DockStyle.Fill;
			Visible = false;
			ProviderKey = providerKey;
			EditorProviders = editorProviders;

			_componentEditorBackColor = componentEditorBackColor;
			_componentEditorBorderColor = componentEditorBorderColor;

			MakeAppropriateEditorsVisible();
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// TabControl isn't matched by UITextScaler's generic recursive switch, so without this,
		/// the walk would never recurse into TabPages at all -- even though TabPage itself (a
		/// Panel subclass) would otherwise be reached just fine once inside. Reached via
		/// IUiScalable rather than a direct ScaleChanged subscription.
		/// </summary>
		/// ------------------------------------------------------------------------------------
		public void ApplyScale(float scale)
		{
			// Unlike ViewTabGroup's hand-rolled tabs, native TabControl re-measures and
			// relayouts its own tab headers automatically when Font changes.
			Font = Program.ScaledDialogFont;

			foreach (TabPage page in TabPages)
				page.ScaleUIFont();
		}

		/// ------------------------------------------------------------------------------------
		public IEditorProvider CurrentEditor => 
			SelectedTab is ComponentEditorTabPage page ? page.EditorProvider : null;

		/// ------------------------------------------------------------------------------------
		protected override void OnDeselecting(TabControlCancelEventArgs e)
		{
			base.OnDeselecting(e);
			if (!e.Cancel && CurrentEditor != null)
				CurrentEditor.PrepareToDeactivate();
		}

		/// ------------------------------------------------------------------------------------
		public void TrySelectEditorOfType(Type componentEditorType)
		{
			if (componentEditorType == null)
				return;

			foreach (TabPage page in TabPages)
			{
				if (page.Controls.Count > 0 && page.Controls[0].GetType() == componentEditorType)
				{
					SelectedTab = page;
					break;
				}
			}
		}

		/// ------------------------------------------------------------------------------------
		public void MakeAppropriateEditorsVisible()
		{
			try
			{
				var visibleEditors = EditorProviders.Where(ep => ep.IsOKToShow).ToList();

				if (visibleEditors.Count == TabPages.Count &&
					GetAreAppropriateEditorsAlreadyVisible(visibleEditors.Select(e => e.GetType()).ToList()))
				{
					return;
				}

				this.SetWindowRedraw(false);

				// Merely clearing TabPages would detach the old pages but not dispose them,
				// so any event subscription a page (or its editor control) made to something
				// outside itself -- e.g. UITextScaler.ScaleChanged -- would stay registered,
				// keeping the page and everything it references reachable indefinitely.
				// Disposing a page removes it from TabPages, so this drains the collection.
				// Each page's own EditorProvider.Control outlives this rebuild -- the same
				// EditorProviders this ComponentEditorsTabControl was constructed with are about
				// to be re-hosted in fresh pages below -- so it's detached first rather than left
				// to cascade-dispose along with the page.
				while (TabPages.Count > 0)
				{
					var page = (ComponentEditorTabPage) TabPages[0];
					page.DetachEditorControl();
					page.Dispose();
				}

				foreach (var editor in EditorProviders.Where(ep => ep.IsOKToShow))
				{
					TabPages.Add(new ComponentEditorTabPage(editor, _componentEditorBorderColor));
					editor.Control.BackColor = _componentEditorBackColor;
					editor.Control.UseWaitCursor = false;
				}

				this.SetWindowRedraw(true);
			}
			catch (ObjectDisposedException)
			{
				// This can happen when shutting down.
			}
		}

		/// ------------------------------------------------------------------------------------
		private bool GetAreAppropriateEditorsAlreadyVisible(ICollection<Type> desiredEditorTypes)
		{
			// SP-823: The editor is being replaced instead of being reused, resulting in incorrect control tab order
			//return TabPages.Cast<TabPage>().All(tp =>
			//    (from object ctrl in tp.Controls select desiredEditorTypes.Contains(ctrl)).FirstOrDefault());

			return TabPages.Cast<TabPage>().All(tp =>
				(from object ctrl in tp.Controls select desiredEditorTypes.Contains(ctrl.GetType())).FirstOrDefault());
		}
	}
}
