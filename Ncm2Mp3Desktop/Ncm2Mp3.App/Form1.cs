using Ncm2Mp3.Core;
using System.ComponentModel;

namespace Ncm2Mp3.App;

public partial class Form1 : Form
{
    private static readonly Color CityBlue = Color.FromArgb(108, 171, 221);
    private static readonly Color CityBlueDark = Color.FromArgb(57, 114, 168);
    private static readonly Color CityBlueLight = Color.FromArgb(231, 243, 252);
    private static readonly Color Surface = Color.FromArgb(246, 249, 252);
    private static readonly Color SurfaceAlt = Color.FromArgb(252, 253, 255);
    private static readonly Color Border = Color.FromArgb(214, 226, 238);
    private static readonly Color TextColor = Color.FromArgb(33, 43, 55);
    private static readonly Color Muted = Color.FromArgb(94, 107, 122);

    private readonly BindingList<ConversionItem> _items = [];
    private readonly List<string> _explicitFiles = [];
    private readonly Dictionary<string, Control> _advancedSections = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Button> _advancedNavButtons = [];
    private readonly NcmFilePlanner _planner = new();
    private readonly ConversionRunner _runner = new(new NativeNcmDump());

    private ToolTip _toolTip = null!;
    private Panel _overlay = null!;
    private Panel _dialog = null!;
    private Panel _dialogBody = null!;
    private Panel _advancedContentHost = null!;

    private TextBox _folderTextBox = null!;
    private TextBox _outputTextBox = null!;
    private TextBox _logTextBox = null!;
    private Label _summaryLabel = null!;
    private ProgressBar _progressBar = null!;
    private Button _convertButton = null!;
    private DataGridView _grid = null!;

    private RadioButton _sameFolderRadio = null!;
    private RadioButton _customFolderRadio = null!;
    private CheckBox _recursiveCheckBox = null!;
    private CheckBox _preserveTreeCheckBox = null!;
    private CheckBox _removeSourceCheckBox = null!;
    private CheckBox _fixMetadataCheckBox = null!;
    private CheckBox _skipExistingCheckBox = null!;
    private NumericUpDown _parallelNumeric = null!;

    private ComboBox _outputFormatComboBox = null!;
    private ComboBox _qualityPresetComboBox = null!;
    private ComboBox _sampleRateComboBox = null!;
    private ComboBox _channelModeComboBox = null!;
    private NumericUpDown _bitrateNumeric = null!;
    private NumericUpDown _flacCompressionNumeric = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        ApplyTheme();
        WireOptionEvents();
        ApplyFormatPreset();
        RebuildQueue();
    }

    private void BuildUi()
    {
        Text = "Q-NCM2E";
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 820);
        Size = new Size(1280, 880);
        Font = new Font("Microsoft YaHei UI", 9F);
        BackColor = Surface;
        AllowDrop = true;
        _toolTip = new ToolTip();

        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        Resize += (_, _) => RepositionOverlay();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(18),
            BackColor = Surface
        };
        root.RowStyles.Add(new RowStyle());
        root.RowStyles.Add(new RowStyle());
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
        Controls.Add(root);

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildToolbar(), 0, 1);
        root.Controls.Add(BuildQueueGrid(), 0, 2);
        root.Controls.Add(BuildFooter(), 0, 3);

        _overlay = BuildAdvancedOverlay();
        Controls.Add(_overlay);
        _overlay.BringToFront();
        RepositionOverlay();
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 12),
            BackColor = Surface
        };

        header.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Q-NCM2E",
            Font = new Font(Font.FontFamily, 24F, FontStyle.Bold),
            ForeColor = CityBlueDark,
            Margin = new Padding(0, 0, 0, 4)
        }, 0, 0);

        header.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(980, 0),
            Text = "\u4e0d\u662f\u4e3a\u4e86\u6298\u817e\u683c\u5f0f\uff0c\u53ea\u662f\u60f3\u628a\u559c\u6b22\u7684\u97f3\u4e50\u597d\u597d\u7559\u4e0b\u6765\u3002",
            Font = new Font(Font.FontFamily, 10F),
            ForeColor = Muted
        }, 0, 1);

        return header;
    }

    private Control BuildToolbar()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 12),
            BackColor = Surface
        };

        toolbar.Controls.Add(MakeButton("\u6dfb\u52a0\u6587\u4ef6", AddFiles));
        toolbar.Controls.Add(MakeButton("\u9009\u62e9\u6587\u4ef6\u5939", ChooseInputFolder));
        toolbar.Controls.Add(MakeButton("\u81ea\u52a8\u68c0\u7d22\u7f51\u6613\u4e91", AutoDetectCloudMusicFolder));
        toolbar.Controls.Add(MakeButton("\u8f93\u51fa\u4f4d\u7f6e", ChooseOutputFolder));
        toolbar.Controls.Add(MakeButton("\u9ad8\u7ea7\u8bbe\u7f6e", ToggleAdvancedOverlay, secondary: true));

        _convertButton = MakeButton("\u5f00\u59cb\u8f6c\u6362", async (_, _) => await StartConversionAsync(), accent: true);
        toolbar.Controls.Add(_convertButton);

        return toolbar;
    }

    private Control BuildQueueGrid()
    {
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            DataSource = _items,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ConversionItem.DisplayName),
            HeaderText = "\u6587\u4ef6",
            FillWeight = 22F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ConversionItem.OutputDirectory),
            HeaderText = "\u8f93\u51fa\u76ee\u5f55",
            FillWeight = 32F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ConversionItem.Status),
            HeaderText = "\u72b6\u6001",
            FillWeight = 9F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ConversionItem.Progress),
            HeaderText = "\u8fdb\u5ea6",
            FillWeight = 8F
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(ConversionItem.Message),
            HeaderText = "\u4fe1\u606f",
            FillWeight = 29F
        });

        _grid.CellFormatting += (_, e) =>
        {
            if (_grid.Columns[e.ColumnIndex].DataPropertyName == nameof(ConversionItem.Status) && e.Value is string status)
            {
                e.Value = TranslateStatus(status);
                e.FormattingApplied = true;
            }
            else if (_grid.Columns[e.ColumnIndex].DataPropertyName == nameof(ConversionItem.Progress) && e.Value is int progress)
            {
                e.Value = $"{progress}%";
                e.FormattingApplied = true;
            }
        };

        return _grid;
    }

    private Control BuildFooter()
    {
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Surface
        };
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var summaryBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Surface,
            Padding = new Padding(0, 4, 0, 4)
        };
        summaryBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        summaryBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        summaryBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _summaryLabel = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = TextColor,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        summaryBar.Controls.Add(_summaryLabel, 0, 0);
        summaryBar.Controls.Add(MakeIconFooterButton("ClearQueueButton", "\uE74D", "\u6e05\u7a7a\u5217\u8868", ClearQueue), 1, 0);

        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Style = ProgressBarStyle.Continuous
        };

        _logTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = SurfaceAlt
        };

        footer.Controls.Add(summaryBar, 0, 0);
        footer.Controls.Add(_progressBar, 0, 1);
        footer.Controls.Add(_logTextBox, 0, 2);
        return footer;
    }

    private Panel BuildAdvancedOverlay()
    {
        var overlay = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(88, 16, 28, 44),
            Visible = false
        };

        _dialog = new Panel
        {
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        overlay.Controls.Add(_dialog);

        var dialogLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.White
        };
        dialogLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        dialogLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
        dialogLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        dialogLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));
        _dialog.Controls.Add(dialogLayout);

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = CityBlueLight,
            Padding = new Padding(24, 22, 24, 18),
            ColumnCount = 2,
            RowCount = 1
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        dialogLayout.Controls.Add(header, 0, 0);

        var closeButton = MakeFooterButton("\u6536\u8d77", ToggleAdvancedOverlay, minWidth: 92);
        closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        closeButton.Margin = new Padding(18, 0, 0, 0);
        header.Controls.Add(closeButton, 1, 0);

        var headerText = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        headerText.RowStyles.Add(new RowStyle());
        headerText.RowStyles.Add(new RowStyle());
        header.Controls.Add(headerText, 0, 0);

        headerText.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "\u9ad8\u7ea7\u8f6c\u7801\u8bbe\u7f6e",
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = CityBlueDark
        }, 0, 0);
        headerText.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(760, 0),
            Text = "\u5e38\u7528\u9009\u9879\u548c ffmpeg \u4e13\u4e1a\u53c2\u6570\u90fd\u5728\u540c\u4e00\u4e2a\u9762\u677f\u91cc\uff0c\u6253\u5f00\u66f4\u5feb\uff0c\u4e5f\u66f4\u4e0d\u5bb9\u6613\u88ab\u622a\u65ad\u3002",
            ForeColor = Muted,
            Font = new Font(Font.FontFamily, 9.5F)
        }, 0, 1);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 12, 18, 14),
            BackColor = Color.White,
            ColumnCount = 3,
            RowCount = 1
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        dialogLayout.Controls.Add(footer, 0, 2);

        var applyButton = MakeButton("\u5e94\u7528\u5e76\u8fd4\u56de", ToggleAdvancedOverlay, accent: true);
        applyButton.MinimumSize = new Size(196, 48);
        applyButton.Padding = new Padding(18, 6, 18, 6);
        applyButton.Anchor = AnchorStyles.Right;

        var restoreButton = MakeFooterButton("\u6062\u590d\u9ed8\u8ba4", RestoreDefaults);
        restoreButton.Anchor = AnchorStyles.Right;
        restoreButton.Margin = new Padding(10, 0, 0, 0);

        var footerLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "\u8bbe\u7f6e\u4f1a\u7acb\u5373\u7528\u4e8e\u961f\u5217\u9884\u89c8\u548c\u540e\u7eed\u8f6c\u6362\u3002",
            ForeColor = Muted,
            TextAlign = ContentAlignment.MiddleLeft
        };
        footer.Controls.Add(footerLabel, 0, 0);
        footer.Controls.Add(applyButton, 1, 0);
        footer.Controls.Add(restoreButton, 2, 0);

        _dialogBody = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            BackColor = Color.White
        };
        dialogLayout.Controls.Add(_dialogBody, 0, 1);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _dialogBody.Controls.Add(body);

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 4, 12, 0),
            BackColor = Color.White
        };
        body.Controls.Add(nav, 0, 0);

        _advancedContentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };
        body.Controls.Add(_advancedContentHost, 1, 0);

        AddAdvancedSection(nav, "input", "\u8f93\u5165\u4e0e\u8f93\u51fa", BuildInputOutputCard());
        AddAdvancedSection(nav, "format", "\u683c\u5f0f\u4e0e\u53c2\u6570", BuildFormatCard());
        AddAdvancedSection(nav, "rules", "\u89c4\u5219\u4e0e\u540e\u5904\u7406", BuildRuleCard());
        AddAdvancedSection(nav, "tips", "\u683c\u5f0f\u63d0\u793a", BuildHintCard());
        SelectAdvancedSection("input");

        overlay.Click += (_, _) =>
        {
            if (overlay.Visible)
            {
                ToggleAdvancedOverlay(this, EventArgs.Empty);
            }
        };
        _dialog.Click += (_, _) => { };

        return overlay;
    }

    private Control BuildInputOutputCard()
    {
        var panel = MakeCard("\u8f93\u5165\u4e0e\u8f93\u51fa");
        var content = MakeCardContent(panel);

        _folderTextBox = MakeReadOnlyTextBox();
        _outputTextBox = MakeReadOnlyTextBox();
        _sameFolderRadio = new RadioButton { AutoSize = true, Text = "\u8f93\u51fa\u5230\u6e90\u6587\u4ef6\u5939", Checked = true };
        _customFolderRadio = new RadioButton { AutoSize = true, Text = "\u8f93\u51fa\u5230\u6307\u5b9a\u6587\u4ef6\u5939" };
        _recursiveCheckBox = new CheckBox { AutoSize = true, Text = "\u9012\u5f52\u5904\u7406\u5b50\u6587\u4ef6\u5939" };
        _preserveTreeCheckBox = new CheckBox { AutoSize = true, Text = "\u4fdd\u7559\u539f\u76ee\u5f55\u7ed3\u6784", Checked = true };

        AddField(content, "\u8f93\u5165\u6587\u4ef6\u5939", _folderTextBox);
        AddField(content, "\u8f93\u51fa\u6587\u4ef6\u5939", _outputTextBox);
        AddField(content, "\u8f93\u51fa\u6a21\u5f0f", Flow(_sameFolderRadio, _customFolderRadio));
        AddField(content, "\u626b\u63cf\u65b9\u5f0f", Flow(_recursiveCheckBox, _preserveTreeCheckBox));

        return panel;
    }

    private Control BuildRuleCard()
    {
        var panel = MakeCard("\u89c4\u5219\u4e0e\u540e\u5904\u7406");
        var content = MakeCardContent(panel);

        _removeSourceCheckBox = new CheckBox { AutoSize = true, Text = "\u6210\u529f\u540e\u5220\u9664 .ncm \u6e90\u6587\u4ef6" };
        _fixMetadataCheckBox = new CheckBox { AutoSize = true, Text = "\u5199\u5165\u6b4c\u66f2\u4fe1\u606f\u548c\u5c01\u9762", Checked = true };
        _skipExistingCheckBox = new CheckBox { AutoSize = true, Text = "\u76ee\u6807\u5df2\u5b58\u5728\u5219\u8df3\u8fc7" };
        _parallelNumeric = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 4,
            Value = 1,
            Width = 80
        };

        AddField(content, "\u540e\u5904\u7406", Flow(_fixMetadataCheckBox, _removeSourceCheckBox, _skipExistingCheckBox));
        AddField(content, "\u5e76\u884c\u6570\u91cf", Flow(_parallelNumeric, MakeInlineHint("1 - 4")));

        return panel;
    }

    private Control BuildFormatCard()
    {
        var panel = MakeCard("\u683c\u5f0f\u4e0e ffmpeg \u53c2\u6570");
        var content = MakeCardContent(panel);

        _outputFormatComboBox = MakeComboBox([
            "\u4fdd\u6301\u539f\u59cb\u683c\u5f0f",
            "FLAC",
            "MP3",
            "AAC (M4A)",
            "Opus",
            "WAV"
        ]);
        _qualityPresetComboBox = MakeComboBox([
            "\u4fdd\u5b88\u9ed8\u8ba4",
            "\u9ad8\u97f3\u8d28",
            "\u9ad8\u538b\u7f29"
        ]);
        _sampleRateComboBox = MakeComboBox([
            "\u4fdd\u6301\u539f\u59cb\u91c7\u6837\u7387",
            "44100 Hz",
            "48000 Hz"
        ]);
        _channelModeComboBox = MakeComboBox([
            "\u4fdd\u6301\u539f\u59cb\u58f0\u9053",
            "\u7acb\u4f53\u58f0",
            "\u5355\u58f0\u9053"
        ]);

        _bitrateNumeric = new NumericUpDown
        {
            Minimum = 96,
            Maximum = 512,
            Increment = 32,
            Value = 320,
            Width = 92
        };
        _flacCompressionNumeric = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 12,
            Value = 5,
            Width = 92
        };

        AddField(content, "\u76ee\u6807\u683c\u5f0f", _outputFormatComboBox);
        AddField(content, "\u8d28\u91cf\u9884\u8bbe", _qualityPresetComboBox);
        AddField(content, "\u6709\u635f\u7801\u7387 (kbps)", Flow(_bitrateNumeric, MakeInlineHint("MP3 / AAC / Opus")));
        AddField(content, "FLAC \u538b\u7f29\u7ea7\u522b", Flow(_flacCompressionNumeric, MakeInlineHint("0 - 12")));
        AddField(content, "\u91c7\u6837\u7387", _sampleRateComboBox);
        AddField(content, "\u58f0\u9053\u6a21\u5f0f", _channelModeComboBox);
        _outputFormatComboBox.SelectedIndexChanged += (_, _) =>
        {
            ApplyFormatPreset();
            RebuildQueue();
        };
        _qualityPresetComboBox.SelectedIndexChanged += (_, _) => ApplyFormatPreset();

        return panel;
    }

    private Control BuildHintCard()
    {
        var panel = MakeCard("\u683c\u5f0f\u63d0\u793a");
        var content = MakeCardContent(panel);

        AddField(content, "\u65e0\u635f\u4f18\u5148", MakeHint("FLAC \u9002\u5408\u4fdd\u7559\u66f4\u591a\u97f3\u9891\u7ec6\u8282\uff0cWAV \u4f53\u79ef\u66f4\u5927\u4f46\u517c\u5bb9\u6027\u5f88\u5f3a\u3002"));
        AddField(content, "\u901a\u7528\u5206\u4eab", MakeHint("MP3 \u548c AAC \u5728\u624b\u673a\u3001\u8f66\u8f7d\u3001\u64ad\u653e\u5668\u4e0a\u66f4\u901a\u7528\uff0cOpus \u5728\u4f4e\u7801\u7387\u4e0b\u8868\u73b0\u66f4\u597d\u3002"));
        AddField(content, "\u5e38\u7528\u642d\u914d", MakeHint("\u5982\u679c\u4e0d\u60f3\u53cd\u590d\u8c03\u53c2\uff0c\u4f18\u5148\u7528 MP3 320 kbps\uff0c\u6216 FLAC + \u9ed8\u8ba4\u538b\u7f29\u7ea7\u522b\u3002"));

        return panel;
    }

    private void ApplyTheme()
    {
        _grid.ColumnHeadersDefaultCellStyle.BackColor = CityBlueDark;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font(Font.FontFamily, 9F, FontStyle.Bold);
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 235, 248);
        _grid.DefaultCellStyle.SelectionForeColor = TextColor;
        _grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _grid.GridColor = Border;
    }

    private void WireOptionEvents()
    {
        _sameFolderRadio.CheckedChanged += (_, _) => RebuildQueue();
        _customFolderRadio.CheckedChanged += (_, _) => RebuildQueue();
        _recursiveCheckBox.CheckedChanged += (_, _) => RebuildQueue();
        _preserveTreeCheckBox.CheckedChanged += (_, _) => RebuildQueue();
        _skipExistingCheckBox.CheckedChanged += (_, _) => RebuildQueue();
        _parallelNumeric.ValueChanged += (_, _) => RebuildQueue();
    }

    private void AddAdvancedSection(Control parent, string key, string title, Control content)
    {
        content.Dock = DockStyle.Fill;
        content.Visible = false;
        _advancedSections[key] = content;
        _advancedContentHost.Controls.Add(content);

        var button = new Button
        {
            Width = 224,
            Height = 48,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(16, 0, 16, 0),
            FlatStyle = FlatStyle.Flat,
            Text = title,
            Tag = key,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = SurfaceAlt,
            ForeColor = CityBlueDark,
            Font = new Font(Font.FontFamily, 9.5F, FontStyle.Bold)
        };
        button.FlatAppearance.BorderColor = Border;
        button.Click += (_, _) => SelectAdvancedSection((string)button.Tag!);
        _advancedNavButtons.Add(button);
        parent.Controls.Add(button);
    }

    private void SelectAdvancedSection(string key)
    {
        foreach (var pair in _advancedSections)
        {
            pair.Value.Visible = string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase);
        }

        foreach (var button in _advancedNavButtons)
        {
            var selected = string.Equals((string?)button.Tag, key, StringComparison.OrdinalIgnoreCase);
            button.BackColor = selected ? CityBlue : SurfaceAlt;
            button.ForeColor = selected ? Color.White : CityBlueDark;
        }
    }

    private Panel MakeCard(string title, bool marginRight = false)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, marginRight ? 14 : 0, 14),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 10, 0, 6),
            BackColor = Color.White
        };
        panel.Controls.Add(contentHost);

        var titleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Text = title,
            Font = new Font(Font.FontFamily, 10.5F, FontStyle.Bold),
            ForeColor = CityBlueDark,
            TextAlign = ContentAlignment.MiddleLeft
        };
        panel.Controls.Add(titleLabel);
        panel.Tag = contentHost;

        return panel;
    }

    private static TableLayoutPanel MakeCardContent(Panel panel)
    {
        var host = panel.Tag as Panel ?? panel;
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 1,
            RowCount = 0,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        host.Controls.Add(content);
        return content;
    }

    private void AddField(TableLayoutPanel parent, string title, Control control)
    {
        var row = parent.RowCount++;
        parent.RowStyles.Add(new RowStyle());

        var field = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 12),
            BackColor = Color.White
        };

        field.Controls.Add(new Label
        {
            AutoSize = true,
            Text = title,
            ForeColor = Muted,
            Margin = new Padding(0, 0, 0, 6)
        }, 0, 0);
        field.Controls.Add(control, 0, 1);

        parent.Controls.Add(field, 0, row);
    }

    private Button MakeButton(string text, EventHandler handler, bool accent = false, bool secondary = false)
    {
        var button = new Button
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(accent ? 138 : 110, 46),
            Padding = new Padding(14, 8, 14, 8),
            Margin = new Padding(0, 0, 10, 10),
            FlatStyle = FlatStyle.Flat,
            Text = text,
            BackColor = accent ? CityBlue : secondary ? Color.White : CityBlueLight,
            ForeColor = accent ? Color.White : CityBlueDark,
            Font = new Font(Font.FontFamily, 9F, accent ? FontStyle.Bold : FontStyle.Regular)
        };
        button.FlatAppearance.BorderColor = accent ? CityBlue : Border;
        button.FlatAppearance.MouseDownBackColor = accent ? CityBlueDark : Color.FromArgb(223, 237, 249);
        button.FlatAppearance.MouseOverBackColor = accent ? Color.FromArgb(92, 155, 206) : Color.FromArgb(238, 246, 252);
        button.Click += handler;
        return button;
    }

    private Button MakeFooterButton(string text, EventHandler handler, int minWidth = 168)
    {
        var button = new Button
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(minWidth, 48),
            Padding = new Padding(18, 8, 18, 8),
            Margin = new Padding(8, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            Text = text,
            BackColor = Color.White,
            ForeColor = CityBlueDark,
            Font = new Font(Font.FontFamily, 9F),
            TextAlign = ContentAlignment.MiddleCenter
        };
        button.FlatAppearance.BorderColor = Border;
        button.Click += handler;
        return button;
    }

    private Button MakeIconFooterButton(string name, string glyph, string tooltip, EventHandler handler)
    {
        var button = new Button
        {
            Name = name,
            AccessibleName = tooltip,
            Size = new Size(48, 48),
            MinimumSize = new Size(48, 48),
            Margin = new Padding(8, 0, 0, 0),
            Padding = new Padding(0),
            FlatStyle = FlatStyle.Flat,
            Text = glyph,
            BackColor = Color.White,
            ForeColor = CityBlueDark,
            Font = new Font("Segoe Fluent Icons", 12F),
            TextAlign = ContentAlignment.MiddleCenter
        };
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(223, 237, 249);
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 246, 252);
        _toolTip.SetToolTip(button, tooltip);
        button.Click += handler;
        return button;
    }

    private static Label MakeHint(string text)
    {
        return new Label
        {
            AutoSize = true,
            MaximumSize = new Size(430, 0),
            ForeColor = Muted,
            Margin = new Padding(0, 0, 0, 8),
            Text = text
        };
    }

    private static Label MakeInlineHint(string text)
    {
        return new Label
        {
            AutoSize = true,
            Text = text,
            ForeColor = Muted,
            Padding = new Padding(0, 6, 0, 0)
        };
    }

    private static TextBox MakeReadOnlyTextBox()
    {
        return new TextBox
        {
            Dock = DockStyle.Top,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            Width = 320
        };
    }

    private static ComboBox MakeComboBox(string[] items)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 240
        };
        combo.Items.AddRange(items);
        combo.SelectedIndex = 0;
        return combo;
    }

    private static FlowLayoutPanel Flow(params Control[] controls)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };

        foreach (var control in controls)
        {
            control.Margin = new Padding(0, 0, 16, 8);
            panel.Controls.Add(control);
        }

        return panel;
    }

    private void AddFiles(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "NetEase NCM files (*.ncm)|*.ncm",
            Multiselect = true,
            Title = "\u9009\u62e9\u4e00\u4e2a\u6216\u591a\u4e2a .ncm \u6587\u4ef6"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _explicitFiles.AddRange(dialog.FileNames);
            RebuildQueue();
        }
    }

    private void ChooseInputFolder(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "\u9009\u62e9\u8981\u626b\u63cf .ncm \u6587\u4ef6\u7684\u6587\u4ef6\u5939"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _folderTextBox.Text = dialog.SelectedPath;
            RebuildQueue();
        }
    }

    private void ChooseOutputFolder(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "\u9009\u62e9\u8f6c\u6362\u540e\u7684\u8f93\u51fa\u6587\u4ef6\u5939"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _outputTextBox.Text = dialog.SelectedPath;
            _customFolderRadio.Checked = true;
            RebuildQueue();
        }
    }

    private void AutoDetectCloudMusicFolder(object? sender, EventArgs e)
    {
        var folder = CloudMusicDownloadPathLocator.FindBestDirectory();
        if (folder is null)
        {
            MessageBox.Show(
                this,
                "\u6ca1\u6709\u5728\u5e38\u89c1\u4f4d\u7f6e\u627e\u5230\u7f51\u6613\u4e91\u4e0b\u8f7d\u76ee\u5f55\uff0c\u53ef\u4ee5\u624b\u52a8\u9009\u62e9\u6587\u4ef6\u5939\u3002",
                "\u672a\u627e\u5230\u4e0b\u8f7d\u76ee\u5f55",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        _folderTextBox.Text = folder;
        _recursiveCheckBox.Checked = true;
        RebuildQueue();
        Log($"\u5df2\u68c0\u7d22\u5230\u7f51\u6613\u4e91\u4e0b\u8f7d\u76ee\u5f55\uff1a{folder}");
    }

    private void ToggleAdvancedOverlay(object? sender, EventArgs e)
    {
        _overlay.Visible = !_overlay.Visible;
        if (_overlay.Visible)
        {
            RepositionOverlay();
            _overlay.BringToFront();
        }
    }

    private void RepositionOverlay()
    {
        if (_dialog is null || IsDisposed)
        {
            return;
        }

        var maxWidth = Math.Min(1080, Math.Max(920, ClientSize.Width - 48));
        var maxHeight = Math.Min(780, Math.Max(680, ClientSize.Height - 40));
        _dialog.Size = new Size(maxWidth, maxHeight);

        var x = Math.Max(20, (ClientSize.Width - _dialog.Width) / 2);
        var y = Math.Max(20, (ClientSize.Height - _dialog.Height) / 2);
        _dialog.Location = new Point(x, y);

    }

    private void RestoreDefaults(object? sender, EventArgs e)
    {
        _sameFolderRadio.Checked = true;
        _customFolderRadio.Checked = false;
        _recursiveCheckBox.Checked = false;
        _preserveTreeCheckBox.Checked = true;
        _removeSourceCheckBox.Checked = false;
        _fixMetadataCheckBox.Checked = true;
        _skipExistingCheckBox.Checked = false;
        _parallelNumeric.Value = 1;
        _outputFormatComboBox.SelectedIndex = 0;
        _qualityPresetComboBox.SelectedIndex = 0;
        _sampleRateComboBox.SelectedIndex = 0;
        _channelModeComboBox.SelectedIndex = 0;
        _bitrateNumeric.Value = 320;
        _flacCompressionNumeric.Value = 5;

        ApplyFormatPreset();
        RebuildQueue();
    }

    private void ApplyFormatPreset()
    {
        var format = GetSelectedOutputFormat();
        var preset = _qualityPresetComboBox?.SelectedIndex ?? 0;

        _bitrateNumeric.Enabled = format is AudioOutputFormat.Mp3 or AudioOutputFormat.Aac or AudioOutputFormat.Opus;
        _flacCompressionNumeric.Enabled = format == AudioOutputFormat.Flac;

        if (format == AudioOutputFormat.Flac)
        {
            _flacCompressionNumeric.Value = preset switch
            {
                1 => 8,
                2 => 12,
                _ => 5
            };
        }
        else if (format is AudioOutputFormat.Mp3 or AudioOutputFormat.Aac or AudioOutputFormat.Opus)
        {
            _bitrateNumeric.Value = preset switch
            {
                1 => 320,
                2 => format == AudioOutputFormat.Opus ? 160 : 192,
                _ => format == AudioOutputFormat.Opus ? 192 : 256
            };
        }
    }

    private void ClearQueue(object? sender, EventArgs e)
    {
        _explicitFiles.Clear();
        _folderTextBox.Clear();
        RebuildQueue();
        Log("\u5217\u8868\u5df2\u6e05\u7a7a\u3002");
    }

    private async Task StartConversionAsync()
    {
        if (_items.Count == 0)
        {
            MessageBox.Show(
                this,
                "\u8bf7\u5148\u6dfb\u52a0 .ncm \u6587\u4ef6\u6216\u9009\u62e9\u5305\u542b .ncm \u7684\u6587\u4ef6\u5939\u3002",
                "\u6ca1\u6709\u53ef\u8f6c\u6362\u7684\u6587\u4ef6",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        _convertButton.Enabled = false;
        _progressBar.Value = 0;
        Log($"\u5f00\u59cb\u8f6c\u6362 {_items.Count} \u4e2a\u6587\u4ef6\u3002");

        var options = ReadOptions();
        var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var progress = new Progress<ConversionItem>(updated =>
        {
            ReplaceItem(updated);
            if (updated.Status is "Done" or "Failed" or "Skipped")
            {
                completed.Add(updated.SourcePath);
            }

            _progressBar.Value = _items.Count == 0
                ? 0
                : Math.Clamp((int)Math.Round(_items.Average(item => item.Progress)), 0, 100);
            UpdateSummary();
        });

        try
        {
            var results = await _runner.RunAsync(_items.ToList(), options, progress);
            var success = results.Count(result => result.Success);
            var failed = results.Count - success;
            Log($"\u8f6c\u6362\u5b8c\u6210\uff1a\u6210\u529f {success} \u4e2a\uff0c\u5931\u8d25 {failed} \u4e2a\u3002");
        }
        catch (Exception ex)
        {
            Log(ex.Message);
            MessageBox.Show(this, ex.Message, "\u8f6c\u6362\u5931\u8d25", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _convertButton.Enabled = true;
            UpdateSummary();
        }
    }

    private void ReplaceItem(ConversionItem updated)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].SourcePath, updated.SourcePath, StringComparison.OrdinalIgnoreCase))
            {
                _items[i] = updated;
                return;
            }
        }
    }

    private void RebuildQueue()
    {
        if (_folderTextBox is null)
        {
            return;
        }

        var source = new ConversionSource(
            _explicitFiles,
            string.IsNullOrWhiteSpace(_folderTextBox.Text) ? null : _folderTextBox.Text);

        var items = _planner.BuildItems(source, ReadOptions());
        _items.Clear();
        foreach (var item in items)
        {
            _items.Add(item);
        }

        UpdateSummary();
    }

    private ConversionOptions ReadOptions()
    {
        var useCustomOutput = _customFolderRadio.Checked && !string.IsNullOrWhiteSpace(_outputTextBox.Text);
        return ConversionOptions.Default with
        {
            OutputMode = useCustomOutput ? OutputMode.CustomFolder : OutputMode.SameAsSource,
            OutputDirectory = useCustomOutput ? _outputTextBox.Text : null,
            Recursive = _recursiveCheckBox.Checked,
            PreserveDirectoryStructure = _preserveTreeCheckBox.Checked,
            RemoveSourceAfterSuccess = _removeSourceCheckBox.Checked,
            FixMetadata = _fixMetadataCheckBox.Checked,
            SkipExisting = _skipExistingCheckBox.Checked,
            MaxParallelism = (int)_parallelNumeric.Value,
            OutputFormat = GetSelectedOutputFormat(),
            Ffmpeg = new FfmpegOptions(
                BitrateKbps: _bitrateNumeric.Enabled ? (int)_bitrateNumeric.Value : null,
                SampleRateHz: GetSelectedSampleRate(),
                ChannelMode: GetSelectedChannelMode(),
                FlacCompressionLevel: (int)_flacCompressionNumeric.Value)
        };
    }

    private AudioOutputFormat GetSelectedOutputFormat() => _outputFormatComboBox.SelectedIndex switch
    {
        1 => AudioOutputFormat.Flac,
        2 => AudioOutputFormat.Mp3,
        3 => AudioOutputFormat.Aac,
        4 => AudioOutputFormat.Opus,
        5 => AudioOutputFormat.Wav,
        _ => AudioOutputFormat.Original
    };

    private int? GetSelectedSampleRate() => _sampleRateComboBox.SelectedIndex switch
    {
        1 => 44100,
        2 => 48000,
        _ => null
    };

    private ChannelMode GetSelectedChannelMode() => _channelModeComboBox.SelectedIndex switch
    {
        1 => ChannelMode.Stereo,
        2 => ChannelMode.Mono,
        _ => ChannelMode.Original
    };

    private void UpdateSummary()
    {
        if (_summaryLabel is null)
        {
            return;
        }

        var done = _items.Count(item => item.Status is "Done" or "Skipped");
        var failed = _items.Count(item => item.Status == "Failed");
        _summaryLabel.Text = $"\u961f\u5217 {_items.Count} \u4e2a | \u5df2\u5b8c\u6210 {done} \u4e2a | \u5931\u8d25 {failed} \u4e2a";
    }

    private void Log(string text)
    {
        _logTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            e.Effect = DragDropEffects.Copy;
        }
    }

    private void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] paths)
        {
            return;
        }

        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                _folderTextBox.Text = path;
            }
            else if (File.Exists(path) && string.Equals(Path.GetExtension(path), ".ncm", StringComparison.OrdinalIgnoreCase))
            {
                _explicitFiles.Add(path);
            }
        }

        RebuildQueue();
    }

    private static string TranslateStatus(string status) => status switch
    {
        "Waiting" => "\u5f85\u8f6c\u6362",
        "Converting" => "\u8f6c\u6362\u4e2d",
        "Done" => "\u5df2\u5b8c\u6210",
        "Failed" => "\u5931\u8d25",
        "Skipped" => "\u5df2\u8df3\u8fc7",
        _ => status
    };
}
