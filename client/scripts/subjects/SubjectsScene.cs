using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;

/// <summary>
/// SubjectsScene — Manage study subjects: add, edit, delete with full validation.
/// </summary>
public partial class SubjectsScene : Control
{
    private VBoxContainer _subjectList;
    private Button        _addBtn;
    private LoadingOverlay _loading;

    // ── Add/Edit form
    private Panel    _formPanel;
    private LineEdit _nameInput;
    private OptionButton _difficultySelect, _preferenceSelect;
    private HSlider  _hoursSlider;
    private Label    _hoursLabel;
    private Button   _saveBtn, _cancelBtn;
    private string   _editingId = null;

    public override void _Ready()
    {
        BuildUI();
        _ = LoadSubjects();
    }

    private void BuildUI()
    {
        var root = new Panel();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var rs = new StyleBoxFlat(); rs.BgColor = UIHelper.Background;
        root.AddThemeStyleboxOverride("panel", rs);
        AddChild(root);

        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        root.AddChild(scroll);

        var main = new VBoxContainer();
        main.OffsetLeft = 20; main.OffsetRight = -20; main.OffsetTop = 16;
        main.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(main);

        // Header
        var header = new HBoxContainer();
        header.AddChild(UIHelper.MakeLabel("📚 My Subjects", 22, UIHelper.Primary, true));
        var spacer = new Control(); spacer.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        header.AddChild(spacer);
        var backBtn = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        backBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        backBtn.Pressed += () => NavigationManager.Instance.GoTo("dashboard");
        header.AddChild(backBtn);
        main.AddChild(header);

        // Add button
        _addBtn = UIHelper.MakeButton("+ Add Subject", UIHelper.Primary, 15);
        _addBtn.CustomMinimumSize = new Vector2(0, 50);
        _addBtn.Pressed += () => OpenForm();
        main.AddChild(_addBtn);

        // Subject list
        _subjectList = new VBoxContainer();
        _subjectList.AddThemeConstantOverride("separation", 10);
        main.AddChild(_subjectList);

        // ── Form overlay ──────────────────────────────────
        _formPanel = new Panel();
        _formPanel.SetAnchorsPreset(LayoutPreset.FullRect);
        _formPanel.Visible = false;
        var formBg = new StyleBoxFlat(); formBg.BgColor = new Color(0, 0, 0, 0.5f);
        _formPanel.AddThemeStyleboxOverride("panel", formBg);
        AddChild(_formPanel);

        var formCard = new Panel();
        formCard.SetAnchorsPreset(LayoutPreset.Center);
        formCard.CustomMinimumSize = new Vector2(340, 460);
        formCard.OffsetLeft = -170; formCard.OffsetRight = 170;
        formCard.OffsetTop  = -230; formCard.OffsetBottom = 230;
        formCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.CardBg, 16));
        _formPanel.AddChild(formCard);

        var formVbox = new VBoxContainer();
        formVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        formVbox.AddThemeConstantOverride("separation", 12);
        formCard.AddChild(formVbox);

        formVbox.AddChild(UIHelper.MakeLabel("Subject Name", 13, UIHelper.TextMuted));
        _nameInput = new LineEdit();
        _nameInput.PlaceholderText = "e.g. Mathematics";
        _nameInput.CustomMinimumSize = new Vector2(0, 46);
        _nameInput.AddThemeStyleboxOverride("normal", UIHelper.InputStyle());
        _nameInput.AddThemeStyleboxOverride("focus",  UIHelper.InputStyle(true));
        formVbox.AddChild(_nameInput);

        formVbox.AddChild(UIHelper.MakeLabel("Difficulty", 13, UIHelper.TextMuted));
        _difficultySelect = new OptionButton();
        _difficultySelect.AddItem("Easy 😊",   0);
        _difficultySelect.AddItem("Medium 🤔", 1);
        _difficultySelect.AddItem("Hard 💪",   2);
        _difficultySelect.Selected = 1;
        _difficultySelect.CustomMinimumSize = new Vector2(0, 44);
        formVbox.AddChild(_difficultySelect);

        formVbox.AddChild(UIHelper.MakeLabel("Your Preference", 13, UIHelper.TextMuted));
        _preferenceSelect = new OptionButton();
        _preferenceSelect.AddItem("❤️ Like",     0);
        _preferenceSelect.AddItem("😐 Neutral",  1);
        _preferenceSelect.AddItem("😓 Dislike",  2);
        _preferenceSelect.Selected = 1;
        _preferenceSelect.CustomMinimumSize = new Vector2(0, 44);
        formVbox.AddChild(_preferenceSelect);

        var hoursRow = new HBoxContainer();
        hoursRow.AddChild(UIHelper.MakeLabel("Weekly Hours", 13, UIHelper.TextMuted));
        var hoursSpace = new Control(); hoursSpace.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        hoursRow.AddChild(hoursSpace);
        _hoursLabel = UIHelper.MakeLabel("4h / week", 13, UIHelper.Primary, true);
        hoursRow.AddChild(_hoursLabel);
        formVbox.AddChild(hoursRow);

        _hoursSlider = new HSlider();
        _hoursSlider.MinValue = 1; _hoursSlider.MaxValue = 20; _hoursSlider.Value = 4;
        _hoursSlider.Step = 0.5;
        _hoursSlider.CustomMinimumSize = new Vector2(0, 32);
        _hoursSlider.ValueChanged += (v) => _hoursLabel.Text = $"{v}h / week";
        formVbox.AddChild(_hoursSlider);

        var btnRow = new HBoxContainer();
        btnRow.AddThemeConstantOverride("separation", 10);
        formVbox.AddChild(btnRow);

        _cancelBtn = UIHelper.MakeButton("Cancel", new Color("#E5E7EB"), 14);
        _cancelBtn.AddThemeColorOverride("font_color", UIHelper.TextMuted);
        _cancelBtn.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _cancelBtn.Pressed += () => CloseForm();
        btnRow.AddChild(_cancelBtn);

        _saveBtn = UIHelper.MakeButton("Save Subject", UIHelper.Primary, 14);
        _saveBtn.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _saveBtn.CustomMinimumSize = new Vector2(0, 48);
        _saveBtn.Pressed += () => _ = SaveSubject();
        btnRow.AddChild(_saveBtn);
    }

    private async Task LoadSubjects()
    {
        _loading = LoadingOverlay.Create("Loading subjects...");
        AddChild(_loading);

        await GameManager.Instance.LoadSubjects();

        _loading?.Hide(); _loading = null;
        RenderSubjects();
    }

    private void RenderSubjects()
    {
        _subjectList.QueueFreeChildren();
        var subjects = GameManager.Instance.Subjects;

        if (subjects.Count == 0)
        {
            var empty = UIHelper.MakeLabel("No subjects yet. Add your first one! 📚", 15, UIHelper.TextMuted);
            empty.HorizontalAlignment = HorizontalAlignment.Center;
            _subjectList.AddChild(empty);
            return;
        }

        foreach (var subj in subjects)
            _subjectList.AddChild(BuildSubjectCard(subj));
    }

    private Panel BuildSubjectCard(SubjectData subj)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(0, 70);
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Color indicator
        var bar = new Panel();
        bar.CustomMinimumSize = new Vector2(5, 0);
        var barStyle = new StyleBoxFlat();
        if (Color.FromHtml(subj.Color) is Color c) barStyle.BgColor = c;
        else barStyle.BgColor = UIHelper.Primary;
        barStyle.CornerRadiusTopLeft = barStyle.CornerRadiusBottomLeft = 8;
        bar.AddThemeStyleboxOverride("panel", barStyle);
        hbox.AddChild(bar);

        // Icon
        var iconLbl = new Label(); iconLbl.Text = subj.Icon ?? "📚";
        iconLbl.AddThemeFontSizeOverride("font_size", 26);
        hbox.AddChild(iconLbl);

        // Info
        var info = new VBoxContainer();
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.AddChild(UIHelper.MakeLabel(subj.Name, 15, UIHelper.TextPrimary, true));
        info.AddChild(UIHelper.MakeLabel(
            $"{CapFirst(subj.Difficulty)} • {CapFirst(subj.Preference)} • {subj.WeeklyHours}h/wk",
            12, UIHelper.TextMuted));
        hbox.AddChild(info);

        // Delete button
        var delBtn = UIHelper.MakeButton("🗑", UIHelper.Danger, 14);
        delBtn.CustomMinimumSize = new Vector2(40, 40);
        string sid = subj.Id;
        delBtn.Pressed += () => _ = DeleteSubject(sid);
        hbox.AddChild(delBtn);

        return card;
    }

    // ── Form Actions ──────────────────────────────────────

    private void OpenForm(SubjectData existing = null)
    {
        _editingId = existing?.Id;
        _nameInput.Text = existing?.Name ?? "";
        _difficultySelect.Selected = existing?.Difficulty switch { "easy" => 0, "hard" => 2, _ => 1 };
        _preferenceSelect.Selected = existing?.Preference switch { "like" => 0, "dislike" => 2, _ => 1 };
        _hoursSlider.Value = existing?.WeeklyHours ?? 4;
        _formPanel.Visible = true;
        AudioManager.Instance?.PlaySound("click");
    }

    private void CloseForm()
    {
        _formPanel.Visible = false;
        _editingId = null;
    }

    private async Task SaveSubject()
    {
        var name = _nameInput.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            ToastNotification.Show(GetTree(), "Please enter a subject name.", ToastNotification.ToastType.Error);
            return;
        }

        string diff = _difficultySelect.Selected switch { 0 => "easy", 2 => "hard", _ => "medium" };
        string pref = _preferenceSelect.Selected switch { 0 => "like", 2 => "dislike", _ => "neutral" };
        float hours = (float)_hoursSlider.Value;

        _saveBtn.Disabled = true; _saveBtn.Text = "Saving...";

        var resp = await ApiManager.Instance.CreateSubject(name, diff, pref, hours);

        _saveBtn.Disabled = false; _saveBtn.Text = "Save Subject";

        if (resp != null)
        {
            CloseForm();
            AudioManager.Instance?.PlaySound("success");
            ToastNotification.Show(GetTree(), $"'{name}' added! 📚", ToastNotification.ToastType.Success);
            await LoadSubjects();
        }
        else
        {
            ToastNotification.Show(GetTree(), "Failed to save subject.", ToastNotification.ToastType.Error);
        }
    }

    private async Task DeleteSubject(string id)
    {
        var resp = await ApiManager.Instance.DeleteSubject(id);
        if (resp != null)
        {
            AudioManager.Instance?.PlaySound("click");
            ToastNotification.Show(GetTree(), "Subject removed.", ToastNotification.ToastType.Info);
            await LoadSubjects();
        }
    }

    private static string CapFirst(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s[1..];
}
