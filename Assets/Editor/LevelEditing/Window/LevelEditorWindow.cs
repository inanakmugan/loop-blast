using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.Core;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The Level Editor window: draws the draft and turns input into
    /// <see cref="EditorSession"/> edits on the Module 07 tools. It holds no
    /// rules; layout math, strokes, session decisions and the live panel live in
    /// <see cref="BoardCanvasLayout"/>, <see cref="StrokeBuilder"/>,
    /// <see cref="EditorSession"/> and <see cref="LivePanelModel"/>. The panels
    /// are split over partial files by area. Commands that open dialogs or
    /// change scenes run from <see cref="EditorApplication.update"/>, never
    /// inside OnGUI, so a modal dialog cannot break the layout pass.
    /// </summary>
    public sealed partial class LevelEditorWindow : EditorWindow
    {
        /// <summary>Window title and dialog title.</summary>
        public const string WindowTitle = "Level Editor";

        /// <summary>Ammo of a Shooter added with Insert: one ammo unit.</summary>
        public const int NewShooterAmmo = LevelValidator.AmmoUnit;

        // Three full-height columns below the toolbar: the palette column keeps its width; the queue column is as wide
        // as QueuePanelWidth derives (room for the maximum queue columns), taking it from the centre column down to
        // CentreMinWidth, and never narrower than QueuePanelMinWidth (then its grid scrolls sideways). The centre column
        // takes the rest and splits into canvas, splitter and bottom area.
        private const float PalettePanelWidth = 300f;
        private const float QueuePanelMinWidth = 300f;
        private const float CentreMinWidth = 240f;
        private const float CanvasMinHeight = 200f;
        private const float BottomAreaMinHeight = 150f;
        private const float SplitterHeight = 5f;
        private const float DefaultCanvasSplit = 0.6f;

        // Used when the toolbar style reports no fixed height.
        private const float ToolbarAllowance = 22f;
        private const float WindowMinWidth = PalettePanelWidth + QueuePanelMinWidth + CentreMinWidth;
        private const float WindowMinHeight = ToolbarAllowance + CanvasMinHeight + SplitterHeight + BottomAreaMinHeight;

        // Slack kept free inside a panel beyond the vertical scrollbar, so no control touches the edge.
        private const float PanelPadding = 4f;
        private const float PanelLabelWidth = 90f;
        private const float ToolbarIdWidth = 110f;
        private const float ToolbarNameWidth = 130f;
        private const float ToolbarCountWidth = 32f;
        private const float ToolbarLabelSpacing = 4f;

        // Undo and Redo show only their verb at a fixed width; the step they act on ("Undo Fill") is the tooltip.
        private const float ToolbarHistoryWidth = 110f;
        private const string SaveLabel = "Save";
        private const string DirtySaveLabel = "Save*";

        private const int DefaultGenerateColumns = 3;
        private const int DefaultGenerateSeed = 1;

        private const string ShortcutPrefix = "Loop Blast/Level Editor/";

        // The canvas background is clearly lighter than empty board cells, and a border outlines the board rect,
        // so the board edge stays visible on an empty or sparse picture.
        private static readonly Color EmptyCellColor = new Color(0.08f, 0.08f, 0.08f);
        private static readonly Color CanvasBackgroundColor = new Color(0.22f, 0.22f, 0.22f);
        private static readonly Color BoardBorderColor = new Color(0.45f, 0.45f, 0.45f);
        private const float BoardBorderWidth = 1f;
        private static readonly Color GridLineColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color SelectionColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color LinkLineColor = Color.white;
        // Status text colours, chosen to read well on the dark editor skin.
        private static readonly Color RedTextColor = new Color(0.95f, 0.35f, 0.35f);
        private static readonly Color AmberTextColor = new Color(0.98f, 0.72f, 0.25f);
        private static readonly Color GreenTextColor = new Color(0.45f, 0.85f, 0.45f);
        private static readonly Color GreyTextColor = new Color(0.6f, 0.6f, 0.6f);

        // Panel separators, like the lines between Unity's own docked panels: dark in the dark skin, mid grey in the light one.
        private const float SeparatorWidth = 1f;
        private static readonly Color DarkSkinSeparatorColor = new Color(0.1f, 0.1f, 0.1f);
        private static readonly Color LightSkinSeparatorColor = new Color(0.6f, 0.6f, 0.6f);
        private const string ExitPlayModeMessage = "Exit Play mode first.";
        private const string WaitForCompileMessage = "Scripts are compiling or assets are importing; press Play again when Unity is idle.";

        // Tool and panel settings survive script reloads; the draft itself does not (accepted, see Module 08).
        [SerializeField] private BoardTool tool = BoardTool.Pencil;
        [SerializeField] private Symmetry symmetry = Symmetry.Off;
        [SerializeField] private bool isRectangleFilled = true;
        [SerializeField] private int currentColor;
        [SerializeField] private bool isImportOpen;
        [SerializeField] private bool isLiveOpen = true;
        [SerializeField] private bool autoSolver = true;
        [SerializeField] private string gridText = string.Empty;
        [SerializeField] private int generateColumns = DefaultGenerateColumns;
        [SerializeField] private QueueProfile generateProfile = QueueProfile.Mixed;
        [SerializeField] private int generateSeed = DefaultGenerateSeed;
        [SerializeField] private int generateHiddenPercent = QueueGenerator.DefaultHiddenPercent;
        [SerializeField] private int generateLinkCount = QueueGenerator.DefaultLinkCount;
        [SerializeField] private ResizeAnchor resizeAnchor = ResizeAnchor.Center;
        [SerializeField] private int replaceFrom;
        [SerializeField] private int replaceTo;
        [SerializeField] private ElementType elementType = ElementType.HardPixel;
        [SerializeField] private int newElementHitCount = ElementTools.DefaultHardPixelHitCount;
        [SerializeField] private int newIceCount = ElementTools.DefaultIceCount;
        [SerializeField] private int newPlankCount = ElementTools.DefaultPlankCount;

        // Canvas share of the centre column (after the splitter); dragged with the splitter.
        [SerializeField] private float canvasSplit = DefaultCanvasSplit;

        private int resizeWidth;
        private int resizeHeight;
        private Vector2 paletteScroll;
        private Vector2 queuePanelScroll;
        private Vector2 queueScroll;
        private Vector2 bottomScroll;

        private IReadOnlyList<DraftColor> masterColors = Array.Empty<DraftColor>();
        private string masterError;
        private EditorSession session;
        private LivePanelModel live;
        private readonly StrokeBuilder stroke = new StrokeBuilder();
        private readonly QueueSelection selection = new QueueSelection();
        // Never serialized and cleared on enable, before a domain reload and on every Play mode change, so a queued
        // Play or Open runs at most once and only in the editor session it was queued in.
        [NonSerialized] private readonly DeferredCommand pendingCommand = new DeferredCommand();
        private int syncedVersion = -1;

        // Board selection (Cells and elements), shared by every tool; clamped whenever the draft changes.
        private readonly BoardSelection boardSelection = new BoardSelection();

        // The last Copy or Cut, for the whole window session; not the system clipboard.
        private SelectionClipboard clipboard;

        [MenuItem("Loop Blast/Level Editor")]
        private static void ShowWindow() => GetWindow<LevelEditorWindow>(WindowTitle);

        /// <summary>
        /// Shows and focuses the Level Editor and opens level <paramref name="name"/>
        /// exactly as its Open menu does: the unsaved-changes prompt first (Cancel
        /// keeps the current draft), then the load. The open runs on the editor's
        /// next update, never inside the caller's OnGUI. For other editor tools,
        /// such as the Play Level window.
        /// </summary>
        public static void OpenLevel(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Level name must not be empty.", nameof(name));
            }

            var window = GetWindow<LevelEditorWindow>(WindowTitle);
            window.Focus();
            window.Queue(() => window.OpenCommand(name));
        }

        private void OnEnable()
        {
            // Nothing queued before a reload or a Play mode change may run now.
            pendingCommand.Clear();
            titleContent = new GUIContent(WindowTitle);
            minSize = new Vector2(WindowMinWidth, WindowMinHeight);
            wantsMouseMove = true;
            // The master palette is loaded first: it supplies the starter colors of New drafts.
            var master = MasterPalette.Load(MasterPalette.DefaultPath);
            masterColors = master.Colors;
            masterError = master.Error;
            session = new EditorSession(LevelCatalog.DefaultFolder, MasterPalette.Starter(masterColors));
            live = new LivePanelModel(LoadCountRule(out countRuleError));
            syncedVersion = -1;

            // After a domain reload the reload file restores the draft exactly; a fresh open (menu, Play Level > Edit,
            // Unity startup) finds no file and keeps the New draft. The file is deleted either way.
            try
            {
                var recovery = DraftRecovery.Start(session, DraftRecovery.DefaultPath, out var selectedColor, out var warning);
                if (recovery == RecoveryOutcome.Restored)
                {
                    currentColor = selectedColor;
                }
                else if (recovery == RecoveryOutcome.Unreadable)
                {
                    Debug.LogWarning(warning);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Level Editor: could not delete '{DraftRecovery.DefaultPath}' ({exception.Message}).");
            }

            // After Restore, which clears the message line; the grid also shows that the master palette is missing.
            if (masterError != null)
            {
                session.SetMessage(masterError, true);
            }

            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
        }

        // Nothing is written here: OnDisable also runs when the window closes, and a closed window must start fresh.
        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            pendingCommand.Clear();
            ReleaseImageTextures();
        }

        // The only place the reload file is written: just before a domain reload, read back by OnEnable after it.
        private void OnBeforeAssemblyReload()
        {
            pendingCommand.Clear();
            WriteRecoveryFile();
        }

        // This project enters Play mode without a domain reload, so the window object lives on across Play mode;
        // a command still waiting when Play mode changes belongs to the old state and is dropped.
        private void OnPlayModeStateChanged(PlayModeStateChange change) => pendingCommand.Clear();

        // Closing the window (after a save or a discard) ends the session: nothing may come back on the next open.
        private void OnDestroy() => DeleteRecoveryFile();

        private void WriteRecoveryFile()
        {
            if (session == null)
            {
                return;
            }

            try
            {
                CommitColorPick();
                DraftRecovery.Write(DraftRecovery.DefaultPath, session.ToRecovered(currentColor));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Level Editor: could not keep the draft across the reload ({exception.Message}).");
            }
        }

        private static void DeleteRecoveryFile()
        {
            try
            {
                DraftRecovery.Delete(DraftRecovery.DefaultPath);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Level Editor: could not delete '{DraftRecovery.DefaultPath}' ({exception.Message}).");
            }
        }

        /// <summary>Unity's close and quit prompt chose Save; the window stays dirty when the save is blocked or cancelled.</summary>
        public override void SaveChanges()
        {
            SaveWithChecks();
            hasUnsavedChanges = session.IsDirty;
        }

        private void OnEditorUpdate()
        {
            var command = pendingCommand.Take();
            if (command != null)
            {
                command();
                Repaint();
            }

            if (colorPick.IsDue(EditorApplication.timeSinceStartup))
            {
                CommitColorPick();
                Repaint();
            }

            live.Observe(session.Version, session.Current, EditorApplication.timeSinceStartup);
            if (live.ShouldRunSolver(EditorApplication.timeSinceStartup, autoSolver))
            {
                RunSolver();
                Repaint();
            }
        }

        private void OnGUI()
        {
            // Any other click or key press in this window ends a color pick first, so it stays its own undo step.
            var type = Event.current.type;
            if (type == EventType.MouseDown || type == EventType.KeyDown)
            {
                CommitColorPick();
            }

            // A click anywhere takes focus away from the queue grid; the grid sets it again when the click is on it.
            if (type == EventType.MouseDown)
            {
                queueHasFocus = false;
            }

            Sync();
            DrawToolbar();

            // Every size comes from the window rect, never from a measured layout, so the Layout and Repaint
            // passes agree. The three widths add up to the window width and the columns reach the bottom edge.
            var toolbarHeight = EditorStyles.toolbar.fixedHeight > 0f ? EditorStyles.toolbar.fixedHeight : ToolbarAllowance;
            var columnHeight = Math.Max(0f, position.height - toolbarHeight);
            var queueWidth = QueuePanelWidth(position.width);
            var centreWidth = Math.Max(CentreMinWidth, position.width - PalettePanelWidth - queueWidth);
            using (new EditorGUILayout.HorizontalScope(GUILayout.Height(columnHeight)))
            {
                var labelWidth = EditorGUIUtility.labelWidth;
                try
                {
                    // One label width for every panel, restored for the rest of the window afterwards.
                    EditorGUIUtility.labelWidth = PanelLabelWidth;
                    DrawPalettePanel(PalettePanelWidth, columnHeight);
                    DrawCentreColumn(centreWidth, columnHeight);
                    DrawQueuePanel(queueWidth, columnHeight);
                }
                finally
                {
                    EditorGUIUtility.labelWidth = labelWidth;
                }
            }

            if (Event.current.type == EventType.Repaint)
            {
                DrawSeparators(toolbarHeight, centreWidth);
            }

            HandleEscape();
        }

        // Escape clears the board selection with any tool. The ShortcutManager rejects Escape as a binding, so it is
        // read here, after the panels: a text field (cancel edit) and the queue grid (cancel a Shooter drag) use it
        // first. During a selection move drag it clears the selection, and the release then moves nothing.
        private void HandleEscape()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode != KeyCode.Escape || EditorGUIUtility.editingTextField)
            {
                return;
            }

            ClearBoardSelection();
            e.Use();
        }

        // Drawn last, in window coordinates, at the same computed edges the columns use.
        private void DrawSeparators(float toolbarHeight, float centreWidth)
        {
            var color = SeparatorColor;
            EditorGUI.DrawRect(new Rect(0f, toolbarHeight, position.width, SeparatorWidth), color);
            EditorGUI.DrawRect(new Rect(PalettePanelWidth, toolbarHeight, SeparatorWidth, position.height - toolbarHeight), color);
            EditorGUI.DrawRect(new Rect(PalettePanelWidth + centreWidth, toolbarHeight, SeparatorWidth, position.height - toolbarHeight), color);
        }

        private static Color SeparatorColor => EditorGUIUtility.isProSkin ? DarkSkinSeparatorColor : LightSkinSeparatorColor;

        // Brings everything derived from the draft up to date; cheap when nothing changed.
        private void Sync()
        {
            live.Observe(session.Version, session.Current, EditorApplication.timeSinceStartup);
            var isDirty = session.IsDirty;
            if (hasUnsavedChanges != isDirty)
            {
                hasUnsavedChanges = isDirty;
            }

            var prompt = session.SavePromptText;
            if (saveChangesMessage != prompt)
            {
                saveChangesMessage = prompt;
            }

            if (syncedVersion == session.Version)
            {
                return;
            }

            syncedVersion = session.Version;
            var draft = session.Current;
            selection.Clamp(draft);
            boardSelection.Clamp(draft);

            currentColor = Math.Max(0, Math.Min(currentColor, draft.Palette.Count - 1));
            resizeWidth = draft.Width;
            resizeHeight = draft.Height;
        }

        private void DrawToolbar()
        {
            var draft = session.Current;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (ToolbarButton(new GUIContent("New")))
                {
                    Queue(NewCommand);
                }

                DrawOpenDropdown();

                // "Save*" while there are unsaved changes; both labels get the wider one's width so nothing shifts.
                var saveWidth = EditorStyles.toolbarButton.CalcSize(new GUIContent(DirtySaveLabel)).x;
                if (ToolbarButton(new GUIContent(session.IsDirty ? DirtySaveLabel : SaveLabel), saveWidth))
                {
                    Queue(SaveCommandOf(this));
                }

                using (new EditorGUI.DisabledScope(session.History.UndoCount == 0))
                {
                    var tooltip = session.History.UndoCount > 0 ? "Undo " + session.History.UndoLabel : "Undo";
                    if (ToolbarButton(new GUIContent("Undo", tooltip), ToolbarHistoryWidth))
                    {
                        UndoStep();
                    }
                }

                using (new EditorGUI.DisabledScope(session.History.RedoCount == 0))
                {
                    var tooltip = session.History.RedoCount > 0 ? "Redo " + session.History.RedoLabel : "Redo";
                    if (ToolbarButton(new GUIContent("Redo", tooltip), ToolbarHistoryWidth))
                    {
                        RedoStep();
                    }
                }

                if (ToolbarButton(new GUIContent("Play")))
                {
                    Queue(PlayCommand);
                }

                GUILayout.Space(ToolbarLabelSpacing);
                GUILayout.Label("Id", GUILayout.ExpandWidth(false));
                var id = EditorGUILayout.DelayedTextField(draft.Id ?? string.Empty, EditorStyles.toolbarTextField, GUILayout.Width(ToolbarIdWidth));
                if (id != draft.Id)
                {
                    session.Apply("Set Id", d => d.Id = id);
                }


                GUILayout.Label("Name", GUILayout.ExpandWidth(false));
                var levelName = EditorGUILayout.DelayedTextField(draft.Name ?? string.Empty, EditorStyles.toolbarTextField, GUILayout.Width(ToolbarNameWidth));
                if (levelName != (draft.Name ?? string.Empty))
                {
                    session.Apply("Set Name", d => d.Name = levelName);
                }

                GUILayout.Label("Trays", GUILayout.ExpandWidth(false));
                var trays = EditorGUILayout.DelayedIntField(draft.TrayCount, EditorStyles.toolbarTextField, GUILayout.Width(ToolbarCountWidth));
                if (trays != draft.TrayCount)
                {
                    session.Apply("Set Trays", d => d.TrayCount = trays);
                }

                GUILayout.Label("Slots", GUILayout.ExpandWidth(false));
                var slots = EditorGUILayout.DelayedIntField(draft.SlotCount, EditorStyles.toolbarTextField, GUILayout.Width(ToolbarCountWidth));
                if (slots != draft.SlotCount)
                {
                    session.Apply("Set Slots", d => d.SlotCount = slots);
                }

                GUILayout.FlexibleSpace();
            }
        }

        // A toolbar button that never stretches: its natural width, or exactly fixedWidth when given.
        private static bool ToolbarButton(GUIContent content, float fixedWidth = 0f)
        {
            var style = EditorStyles.toolbarButton;
            var width = fixedWidth > 0f ? fixedWidth : style.CalcSize(content).x;
            var rect = GUILayoutUtility.GetRect(content, style, GUILayout.Width(width), GUILayout.ExpandWidth(false));
            return GUI.Button(rect, content, style);
        }

        private void DrawOpenDropdown()
        {
            var content = new GUIContent("Open");
            var rect = GUILayoutUtility.GetRect(content, EditorStyles.toolbarDropDown, GUILayout.ExpandWidth(false));
            if (!EditorGUI.DropdownButton(rect, content, FocusType.Passive, EditorStyles.toolbarDropDown))
            {
                return;
            }

            var menu = new GenericMenu();
            var names = LevelCatalog.List(LevelCatalog.DefaultFolder);
            foreach (var name in names)
            {
                var level = name;
                menu.AddItem(new GUIContent(level), level == session.OpenedFrom, () => Queue(() => OpenCommand(level)));
            }

            if (names.Count == 0)
            {
                menu.AddDisabledItem(new GUIContent($"No levels in {LevelCatalog.DefaultFolder}"));
            }

            menu.DropDown(rect);
        }

        private void Queue(Action command)
        {
            CommitColorPick();
            pendingCommand.Set(command);
        }

        private static Action SaveCommandOf(LevelEditorWindow window) => () => window.SaveWithChecks();

        // Width left for controls inside a side panel: the panel minus a vertical scrollbar and the padding.
        private static float InnerWidth(float panelWidth)
        {
            var scrollbar = GUI.skin.verticalScrollbar;
            return panelWidth - scrollbar.fixedWidth - scrollbar.margin.horizontal - 2f * PanelPadding;
        }

        // Width of each of count buttons sharing a row of rowWidth, after the margins GUILayout puts around and between them.
        private static float ButtonWidth(float rowWidth, int count, GUIStyle style)
        {
            var margin = Math.Max(style.margin.left, style.margin.right);
            return Math.Max(0f, (float)Math.Floor((rowWidth - (count + 1) * margin) / count));
        }

        // A side panel's scroll view: vertical scrolling only, the horizontal scrollbar is never shown.
        private static EditorGUILayout.ScrollViewScope VerticalScroll(Vector2 scroll, params GUILayoutOption[] options) =>
            new EditorGUILayout.ScrollViewScope(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUI.skin.scrollView, options);

        private void UndoStep()
        {
            CommitColorPick();
            session.Undo();
            Repaint();
        }

        private void RedoStep()
        {
            CommitColorPick();
            session.Redo();
            Repaint();
        }

        private void NewCommand()
        {
            if (!ConfirmDiscard())
            {
                return;
            }

            session.New();
            ClearDraftUiState();
        }

        private void OpenCommand(string name)
        {
            if (!ConfirmDiscard())
            {
                return;
            }

            if (session.Open(name))
            {
                ClearDraftUiState();
            }
        }

        // A new or opened draft starts without the previous draft's selection and import state. The session itself
        // already dropped the last PNG import (its outlier report and Accept nearest) in New and Open.
        private void ClearDraftUiState()
        {
            selection.Clear();
            boardSelection.Clear();
            gridText = string.Empty;

            // A focused text area keeps showing its own buffer; drop focus so the cleared field shows.
            GUIUtility.keyboardControl = 0;
        }

        // True when the caller may drop the current draft: it is clean, saved now, or the user chose Don't Save.
        private bool ConfirmDiscard()
        {
            if (!session.IsDirty)
            {
                return true;
            }

            // DisplayDialogComplex returns 0 for ok, 1 for cancel (also Escape), 2 for alt.
            switch (EditorUtility.DisplayDialogComplex(WindowTitle, session.SavePromptText, "Save", "Cancel", "Don't Save"))
            {
                case 0:
                    return SaveWithChecks();
                case 2:
                    return true;
                default:
                    return false;
            }
        }

        // Save with the overwrite confirmation; true when the file now holds the draft.
        private bool SaveWithChecks()
        {
            if (session.CheckSave() == SaveCheck.ConfirmOverwrite &&
                !EditorUtility.DisplayDialog(WindowTitle, $"A level named '{session.Current.Id}' already exists. Overwrite it?", "Overwrite", "Cancel"))
            {
                return false;
            }

            return session.Save().Succeeded;
        }

        private void PlayCommand()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                session.SetMessage(ExitPlayModeMessage, true);
                return;
            }

            // Unity holds a Play request made during compilation and enters Play mode after the reload, which
            // looks like Play starting by itself; refuse instead.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                session.SetMessage(WaitForCompileMessage, true);
                return;
            }

            live.Observe(session.Version, session.Current, EditorApplication.timeSinceStartup);
            if (live.Level == null)
            {
                session.SetMessage($"Play refused: the draft does not build ({live.BuildProblems.Count} problem(s), see the live panel).", true);
                return;
            }

            if (live.ValidatorLines.Count > 0)
            {
                session.SetMessage($"Play refused: {live.ValidatorLines.Count} validator error(s), see the live panel.", true);
                return;
            }

            if (!SaveWithChecks() || !SceneSetup.OpenGameSceneIfNotActive())
            {
                return;
            }

            SessionState.SetString(LevelSelection.EditorOverrideKey, session.Current.Id);

            // The override plays the open Game scene, not the Menu start scene.
            PlayStartScene.Refresh();
            EditorApplication.EnterPlaymode();
        }

        private void SelectTool(BoardTool value)
        {
            tool = value;
            Repaint();
        }

        // Context shortcuts: active only while this window has focus, and they take precedence over
        // Unity's global bindings on the same keys (Edit > Undo, File > Save, the scene tools).

        [Shortcut(ShortcutPrefix + "Undo", typeof(LevelEditorWindow), KeyCode.Z, ShortcutModifiers.Action)]
        private static void UndoShortcut(ShortcutArguments args) => (args.context as LevelEditorWindow)?.UndoStep();

        [Shortcut(ShortcutPrefix + "Redo", typeof(LevelEditorWindow), KeyCode.Y, ShortcutModifiers.Action)]
        private static void RedoShortcut(ShortcutArguments args) => (args.context as LevelEditorWindow)?.RedoStep();

        [Shortcut(ShortcutPrefix + "Redo (Shift)", typeof(LevelEditorWindow), KeyCode.Z, ShortcutModifiers.Action | ShortcutModifiers.Shift)]
        private static void RedoShiftShortcut(ShortcutArguments args) => (args.context as LevelEditorWindow)?.RedoStep();

        [Shortcut(ShortcutPrefix + "Save", typeof(LevelEditorWindow), KeyCode.S, ShortcutModifiers.Action)]
        private static void SaveShortcut(ShortcutArguments args) => (args.context as LevelEditorWindow)?.Queue(SaveCommandOf((LevelEditorWindow)args.context));

        [Shortcut(ShortcutPrefix + "Pencil", typeof(LevelEditorWindow), KeyCode.B, ShortcutModifiers.None)]
        private static void PencilShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Pencil);

        [Shortcut(ShortcutPrefix + "Eraser", typeof(LevelEditorWindow), KeyCode.E, ShortcutModifiers.None)]
        private static void EraserShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Eraser);

        [Shortcut(ShortcutPrefix + "Fill", typeof(LevelEditorWindow), KeyCode.G, ShortcutModifiers.None)]
        private static void FillShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Fill);

        [Shortcut(ShortcutPrefix + "Rectangle", typeof(LevelEditorWindow), KeyCode.R, ShortcutModifiers.None)]
        private static void RectangleShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Rectangle);

        [Shortcut(ShortcutPrefix + "Element", typeof(LevelEditorWindow), KeyCode.U, ShortcutModifiers.None)]
        private static void ElementShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Element);

        [Shortcut(ShortcutPrefix + "Select", typeof(LevelEditorWindow), KeyCode.V, ShortcutModifiers.None)]
        private static void SelectShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Select);

        [Shortcut(ShortcutPrefix + "Surprise", typeof(LevelEditorWindow), KeyCode.S, ShortcutModifiers.None)]
        private static void SurpriseShortcut(ShortcutArguments args) => ToolShortcut(args, BoardTool.Surprise);

        // Deletes the selected Shooters while the queue grid has focus (last click was on it); otherwise the board
        // selection, with any tool.
        [Shortcut(ShortcutPrefix + "Delete", typeof(LevelEditorWindow), KeyCode.Delete, ShortcutModifiers.None)]
        private static void DeleteShortcut(ShortcutArguments args)
        {
            if (!(ActiveWindow(args) is LevelEditorWindow window))
            {
                return;
            }

            if (window.queueHasFocus)
            {
                window.DeleteShooters(window.selection.Shooters(window.session.Current));
            }
            else
            {
                window.DeleteBoardSelection();
            }
        }

        // Copy, Cut, Paste and the arrows act on the board selection with any tool. As context shortcuts they keep
        // these keys from Unity's own bindings (Scene view, Edit menu) while this window has focus. Escape is read in
        // OnGUI instead (HandleEscape).

        [Shortcut(ShortcutPrefix + "Copy", typeof(LevelEditorWindow), KeyCode.C, ShortcutModifiers.Action)]
        private static void CopyShortcut(ShortcutArguments args) => ActiveWindow(args)?.CopyBoardSelection();

        [Shortcut(ShortcutPrefix + "Cut", typeof(LevelEditorWindow), KeyCode.X, ShortcutModifiers.Action)]
        private static void CutShortcut(ShortcutArguments args) => ActiveWindow(args)?.CutBoardSelection();

        [Shortcut(ShortcutPrefix + "Paste", typeof(LevelEditorWindow), KeyCode.V, ShortcutModifiers.Action)]
        private static void PasteShortcut(ShortcutArguments args) => ActiveWindow(args)?.PasteClipboard();

        [Shortcut(ShortcutPrefix + "Nudge Left", typeof(LevelEditorWindow), KeyCode.LeftArrow, ShortcutModifiers.None)]
        private static void NudgeLeftShortcut(ShortcutArguments args) => ActiveWindow(args)?.NudgeBoardSelection(-1, 0);

        [Shortcut(ShortcutPrefix + "Nudge Right", typeof(LevelEditorWindow), KeyCode.RightArrow, ShortcutModifiers.None)]
        private static void NudgeRightShortcut(ShortcutArguments args) => ActiveWindow(args)?.NudgeBoardSelection(1, 0);

        [Shortcut(ShortcutPrefix + "Nudge Up", typeof(LevelEditorWindow), KeyCode.UpArrow, ShortcutModifiers.None)]
        private static void NudgeUpShortcut(ShortcutArguments args) => ActiveWindow(args)?.NudgeBoardSelection(0, -1);

        [Shortcut(ShortcutPrefix + "Nudge Down", typeof(LevelEditorWindow), KeyCode.DownArrow, ShortcutModifiers.None)]
        private static void NudgeDownShortcut(ShortcutArguments args) => ActiveWindow(args)?.NudgeBoardSelection(0, 1);

        // The window a selection shortcut acts on, or null while a text field is edited (its keys are text then).
        // A pending color pick is committed first so it stays its own undo step.
        private static LevelEditorWindow ActiveWindow(ShortcutArguments args)
        {
            if (EditorGUIUtility.editingTextField || !(args.context is LevelEditorWindow window))
            {
                return null;
            }

            window.CommitColorPick();
            return window;
        }

        private static void ToolShortcut(ShortcutArguments args, BoardTool value)
        {
            // Letters typed into a text field are text, not tool switches.
            if (EditorGUIUtility.editingTextField)
            {
                return;
            }

            (args.context as LevelEditorWindow)?.SelectTool(value);
        }
    }
}
