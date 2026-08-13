using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MiraclesPcApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    private static readonly string[] StatKeys = ["Mag", "Int", "Ref", "Awr", "Cha", "Lck", "End", "Str"];
    private static readonly string[] SheetTypes = ["RP", "Adventurer RP", "Full RPG"];
    private static readonly string[] Elements = ["", "PHY", "ENE", "PSY", "FIR", "ICE", "WIN", "LNG", "LIG", "DAR", "ALM"];
    private static readonly string[] CombatElements = ["PHY", "ENE", "PSY", "FIR", "ICE", "WIN", "LNG", "LIG", "DAR", "ALM"];
    private static readonly string[] StatusKeys = ["break", "topple", "weaken", "sealed", "rage", "bleed", "poison", "immolate", "stun", "sleep", "frozen", "dizzy", "blind", "confusion"];
    private static readonly string[] EnemyCategories = ["enemy", "boss", "npc"];
    private static readonly SkillDef[] Skills =
    [
        new("enchantment", "Enchantment", "Mag", "M"),
        new("evocation", "Evocation", "Mag", "M"),
        new("thaumaturgy", "Thaumaturgy", "Mag", "M"),
        new("crafting", "Crafting", "Int", "I"),
        new("medical", "Medical", "Int", "I"),
        new("science", "Science", "Int", "I"),
        new("rangedWeapons", "Ranged Weapons", "Ref", "R"),
        new("sneak", "Sneak", "Ref", "R"),
        new("advancedWeapons", "Advanced Weapons", "Awr", "A"),
        new("explosives", "Explosives", "Awr", "A"),
        new("lockpick", "Lockpick", "Awr", "A"),
        new("barter", "Barter", "Cha", "C"),
        new("conversation", "Conversation", "Cha", "C"),
        new("unarmed", "Unarmed", "End", "E"),
        new("survival", "Survival", "End", "E"),
        new("meleeWeapons", "Melee Weapons", "Str", "S")
    ];

    private readonly Random random = new();
    private readonly List<CharacterProfile> characters = [];
    private readonly Dictionary<string, TextBox> profileBoxes = [];
    private readonly Dictionary<string, NumericUpDown> statBoxes = [];
    private readonly Dictionary<string, CheckBox> trainedBoxes = [];
    private readonly Dictionary<string, Label> skillLabels = [];
    private readonly Dictionary<string, NumericUpDown> skillPointBoxes = [];
    private readonly Dictionary<string, ListBox> enemyLists = [];
    private readonly List<EnemyProfile> enemies = [];
    private readonly List<BattleParticipant> battleOrder = [];
    private readonly string appDirectory;
    private readonly string storagePath;
    private readonly string legacyCharacterPath;

    private CharacterProfile current = CharacterProfile.Blank();
    private ListBox characterList = new();
    private ListBox battleList = new();
    private ListBox activeAbilityList = new();
    private TabControl mainTabs = new();
    private TabControl enemySuiteTabs = new();
    private ComboBox typeBox = new();
    private ComboBox levelBox = new();
    private ComboBox battleCharacterBox = new();
    private ComboBox battleEnemyBox = new();
    private Label status = new();
    private Label progression = new();
    private Label statBudget = new();
    private Label activeTurnLabel = new();
    private ListBox sheetAbilityList = new();
    private ListBox passiveSkillList = new();
    private ListBox combatActionList = new();
    private ListBox equipmentList = new();
    private ComboBox affinityBox = new();
    private CheckedListBox resistancesBox = new();
    private CheckedListBox weaknessesBox = new();
    private PictureBox profilePicture = new();
    private PictureBox activeCharacterPicture = new();
    private Label activeSidebarCaption = new();
    private Label activeCharacterName = new();
    private TextBox activeCharacterProfile = new();
    private TextBox sheetBox = new();
    private ComboBox rollCheckBox = new();
    private ComboBox actionRollBox = new();
    private ComboBox battleTargetBox = new();
    private ComboBox battleRangeBox = new();
    private NumericUpDown battleSituationalBox = new();
    private TextBox battleResultBox = new();
    private PictureBox battleTargetPicture = new();
    private Label battleTargetName = new();
    private TextBox battleTargetProfile = new();
    private bool refreshingCharacterList;
    private bool refreshingEnemyLists;
    private bool refreshingStatsAndSkills;

    private readonly Dictionary<string, TextBox> enemyNameBoxes = [];
    private readonly Dictionary<string, NumericUpDown> enemyMaxHpBoxes = [];
    private readonly Dictionary<string, NumericUpDown> enemyCurrentHpBoxes = [];
    private readonly Dictionary<string, TextBox> enemyStatusBoxes = [];
    private readonly Dictionary<string, TextBox> enemyNotesBoxes = [];
    private readonly Dictionary<string, ComboBox> enemyAffinityBoxes = [];
    private readonly Dictionary<string, CheckedListBox> enemyResistanceChecks = [];
    private readonly Dictionary<string, CheckedListBox> enemyWeaknessChecks = [];
    private readonly Dictionary<string, ListBox> enemyEquipmentLists = [];
    private readonly Dictionary<string, NumericUpDown> enemyLevelBoxes = [];
    private readonly Dictionary<string, ListBox> enemyPassiveLists = [];
    private readonly Dictionary<string, ListBox> enemyCombatActionLists = [];
    private readonly Dictionary<string, ListBox> enemySheetAbilityLists = [];
    private readonly Dictionary<string, PictureBox> enemyPictureBoxes = [];
    private readonly Dictionary<string, Dictionary<string, TextBox>> enemyProfileBoxes = [];
    private readonly Dictionary<string, Dictionary<string, NumericUpDown>> enemyStatBoxes = [];

    public MainForm()
    {
        Text = "MIRACLES";
        MinimumSize = new Size(1120, 760);
        StartPosition = FormStartPosition.CenterScreen;

        appDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MIRACLES");
        storagePath = Path.Combine(appDirectory, "miracles-state.json");
        legacyCharacterPath = Path.Combine(appDirectory, "characters.json");

        LoadState();
        if (characters.Count == 0)
        {
            characters.Add(CharacterProfile.Blank());
        }
        if (ClearExternalPictureReferences())
        {
            SaveState();
        }
        current = characters[0];
        BuildLayout();
        RefreshAll();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(root);
        root.Controls.Add(BuildManagementMenu(), 0, 0);

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(12)
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(shell, 0, 1);

        shell.Controls.Add(BuildSidebar(), 0, 0);

        mainTabs = new TabControl { Dock = DockStyle.Fill };
        mainTabs.TabPages.Add(Tab("Character", BuildCharacterSuiteTab()));
        mainTabs.TabPages.Add(Tab("Enemies", BuildEnemySuiteTab()));
        mainTabs.TabPages.Add(Tab("Battle", BuildBattleTab()));
        mainTabs.TabPages.Add(Tab("Rolls", BuildRollsTab()));
        mainTabs.SelectedIndexChanged += (_, _) =>
        {
            SaveCurrentFromFields();
            RefreshAll();
        };
        shell.Controls.Add(mainTabs, 1, 0);
    }

    private MenuStrip BuildManagementMenu()
    {
        var menu = new MenuStrip { Dock = DockStyle.Top };
        MainMenuStrip = menu;
        menu.Items.Add(CharacterMenu());
        menu.Items.Add(EntityMenu("Enemy", "enemy"));
        menu.Items.Add(EntityMenu("Boss", "boss"));
        menu.Items.Add(EntityMenu("NPC", "npc"));
        menu.Items.Add(HelpMenu());
        return menu;
    }

    private ToolStripMenuItem CharacterMenu()
    {
        var menu = new ToolStripMenuItem("Character");
        menu.DropDownItems.Add("Add", null, (_, _) => NewCharacter());
        menu.DropDownItems.Add("Copy", null, (_, _) => CopyCurrentCharacter());
        menu.DropDownItems.Add("Import File", null, (_, _) => ImportMiraclesFile());
        menu.DropDownItems.Add("Paste Import", null, (_, _) => ImportPastedSheet());
        menu.DropDownItems.Add("Export", null, (_, _) => ExportCurrentCharacter());
        menu.DropDownItems.Add("Import Campaign Book", null, (_, _) => ImportCampaignBook());
        menu.DropDownItems.Add("Export Campaign Book", null, (_, _) => ExportCampaignBook());
        menu.DropDownItems.Add("Delete", null, (_, _) => DeleteCharacter());
        return menu;
    }

    private ToolStripMenuItem EntityMenu(string title, string category)
    {
        var menu = new ToolStripMenuItem(title);
        menu.DropDownItems.Add("Add", null, (_, _) => NewEnemy(category));
        menu.DropDownItems.Add("Copy", null, (_, _) => CopySelectedEnemy(category));
        menu.DropDownItems.Add("Import File", null, (_, _) => ImportMiraclesFile(category));
        menu.DropDownItems.Add("Export", null, (_, _) => ExportSelectedEnemy(category));
        menu.DropDownItems.Add($"Import {BookDisplayName(category)}", null, (_, _) => ImportEnemyBook(category));
        menu.DropDownItems.Add($"Export {BookDisplayName(category)}", null, (_, _) => ExportEnemyBook(category));
        menu.DropDownItems.Add("Delete", null, (_, _) => DeleteSelectedEnemy(category));
        return menu;
    }

    private ToolStripMenuItem HelpMenu()
    {
        var menu = new ToolStripMenuItem("Help");
        menu.DropDownItems.Add("MIRACLES App Help", null, (_, _) => ShowAppHelp());
        return menu;
    }

    private static TabPage Tab(string title, Control content)
    {
        content.Dock = DockStyle.Fill;
        var page = new TabPage(title);
        page.Controls.Add(content);
        return page;
    }

    private Control BuildSidebar()
    {
        var panel = Stack();
        panel.Dock = DockStyle.Fill;
        panel.Controls.Add(Title("MIRACLES"));
        activeSidebarCaption = TextLine("Active Character");
        panel.Controls.Add(activeSidebarCaption);

        activeCharacterPicture = new PictureBox
        {
            Width = 240,
            Height = 220,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 250, 252),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        panel.Controls.Add(activeCharacterPicture);

        activeCharacterName = Section("No Character");
        activeCharacterName.Width = 240;
        panel.Controls.Add(activeCharacterName);

        activeCharacterProfile = new TextBox
        {
            Width = 240,
            Height = 310,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(activeCharacterProfile);

        status = TextLine("Ready.");
        status.BackColor = Color.FromArgb(255, 253, 247);
        status.BorderStyle = BorderStyle.FixedSingle;
        status.Padding = new Padding(8);
        status.Width = 240;
        panel.Controls.Add(status);
        return panel;
    }

    private Control BuildCharacterSuiteTab()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(Tab("Characters", BuildCharacterManagerTab()));
        tabs.TabPages.Add(Tab("Profile", BuildProfileTab()));
        tabs.TabPages.Add(Tab("Stats", BuildStatsTab()));
        tabs.TabPages.Add(Tab("Abilities", BuildAbilitiesTab()));
        tabs.TabPages.Add(Tab("Combat", BuildCombatTab()));
        tabs.TabPages.Add(Tab("Sheet", BuildSheetTab()));
        tabs.SelectedIndexChanged += (_, _) =>
        {
            SaveCurrentFromFields();
            RefreshAll();
        };
        return tabs;
    }

    private Control BuildCharacterManagerTab()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1,
            Padding = new Padding(14)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        characterList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        characterList.SelectedIndexChanged += (_, _) =>
        {
            if (refreshingCharacterList)
            {
                return;
            }
            if (characterList.SelectedIndex < 0 || characterList.SelectedIndex >= characters.Count)
            {
                return;
            }
            SaveCurrentFromFields();
            current = characters[characterList.SelectedIndex];
            RefreshAll();
            SetStatus($"Opened {current.Name}.");
        };
        panel.Controls.Add(characterList, 0, 0);
        return panel;
    }

    private Control BuildProfileTab()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(14)
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 260));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        profilePicture = PortraitBox();
        shell.Controls.Add(BuildPictureEditor(profilePicture, (_, _) => ChooseProfilePicture(), (_, _) => PasteProfilePicture(), (_, _) => ClearProfilePicture()), 0, 0);

        var panel = StackScroll();
        panel.Controls.Add(Section("Character Profile"));

        typeBox = DropDown(SheetTypes);
        typeBox.SelectedIndexChanged += (_, _) =>
        {
            if (typeBox.SelectedItem is string type)
            {
                current.Type = type;
            }
        };
        panel.Controls.Add(Field("Sheet Type", typeBox));

        foreach (string key in CharacterProfile.ProfileKeys)
        {
            var box = new TextBox { Width = 520 };
            profileBoxes[key] = box;
            panel.Controls.Add(Field(key, box));
        }
        panel.Controls.Add(Button("Save Profile", (_, _) => SaveCurrent()));
        shell.Controls.Add(panel, 0, 1);
        return shell;
    }

    private Control BuildStatsTab()
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Stats And Skills"));
        progression = TextLine("");
        statBudget = TextLine("");
        panel.Controls.Add(progression);

        levelBox = DropDown(["1", "2", "3", "4", "5", "6"]);
        levelBox.SelectedIndexChanged += (_, _) =>
        {
            if (current.ProgressionMode == "creation")
            {
                current.Level = levelBox.SelectedIndex + 1;
                CapStatsToBudget("");
                CapSkillDraftToBudget("");
                RefreshStatsAndSkills();
            }
        };
        panel.Controls.Add(Field("Level", levelBox));
        panel.Controls.Add(statBudget);

        foreach (string stat in StatKeys)
        {
            var box = NumberBox(0, 10);
            box.ValueChanged += (_, _) =>
            {
                if (refreshingStatsAndSkills)
                {
                    return;
                }
                current.Stats[stat] = (int)box.Value;
                CapStatsToBudget(stat);
                CapSkillDraftToBudget("");
                RefreshStatsAndSkills();
            };
            statBoxes[stat] = box;
            panel.Controls.Add(Field(stat, box));
        }

        panel.Controls.Add(Section("Skills"));
        panel.Controls.Add(TextLine("Pick 3 trained skills during creation. After saving, trained skill choices lock."));
        foreach (SkillDef skill in Skills)
        {
            var group = new GroupBox { Text = $"({skill.Prefix}) {skill.Label}", Width = 760, Height = 94 };
            var inner = Flow();
            inner.Dock = DockStyle.Fill;

            var trained = new CheckBox { Text = "Trained" };
            trained.CheckedChanged += (_, _) =>
            {
                if (refreshingStatsAndSkills)
                {
                    return;
                }
                if (trained.Checked)
                {
                    current.TrainedSkills.Add(skill.Key);
                }
                else
                {
                    current.TrainedSkills.Remove(skill.Key);
                }
                RefreshStatsAndSkills();
            };
            trainedBoxes[skill.Key] = trained;
            inner.Controls.Add(trained);

            var value = TextLine("");
            value.Width = 210;
            skillLabels[skill.Key] = value;
            inner.Controls.Add(value);

            inner.Controls.Add(new Label { Text = "Level-up points", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            var points = NumberBox(0, 999);
            points.ValueChanged += (_, _) =>
            {
                if (refreshingStatsAndSkills)
                {
                    return;
                }
                current.SkillDraft[skill.Key] = (int)points.Value;
                CapSkillDraftToBudget(skill.Key);
                RefreshStatsAndSkills();
            };
            skillPointBoxes[skill.Key] = points;
            inner.Controls.Add(points);
            group.Controls.Add(inner);
            panel.Controls.Add(group);
        }

        var buttons = Flow();
        buttons.Controls.Add(Button("Save Math", (_, _) => SaveProgression()));
        buttons.Controls.Add(Button("Level Up", (_, _) => BeginLevelUp()));
        buttons.Controls.Add(Button("Reset Changes", (_, _) => ResetLevelUpDraft()));
        buttons.Controls.Add(Button("Confirm", (_, _) => ConfirmLevelUp()));
        panel.Controls.Add(buttons);
        return panel;
    }

    private Control BuildAbilitiesTab()
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Active And Passive Abilities"));
        panel.Controls.Add(TextLine("These are roleplay/adventurer abilities saved on the current character."));
        sheetAbilityList = new ListBox { Width = 760, Height = 240 };
        panel.Controls.Add(sheetAbilityList);

        var buttons = Flow();
        buttons.Controls.Add(Button("Add Active", (_, _) => EditSheetAbility(null, "active")));
        buttons.Controls.Add(Button("Add Passive", (_, _) => EditSheetAbility(null, "passive")));
        buttons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedAbility(sheetAbilityList, current.SheetAbilities, true)));
        buttons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedAbility(sheetAbilityList, current.SheetAbilities)));
        panel.Controls.Add(buttons);
        return panel;
    }

    private Control BuildCombatTab()
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Combat Profile"));
        affinityBox = DropDown(Elements);
        panel.Controls.Add(Field("Elemental Affinity", affinityBox));
        resistancesBox = ElementChecklist();
        weaknessesBox = ElementChecklist();
        panel.Controls.Add(Field("Resistances", resistancesBox));
        panel.Controls.Add(Field("Weaknesses", weaknessesBox));
        panel.Controls.Add(Button("Save Combat Profile", (_, _) => SaveCurrent()));

        panel.Controls.Add(Section("Equipment"));
        equipmentList = new ListBox { Width = 760, Height = 180 };
        panel.Controls.Add(equipmentList);
        var equipmentButtons = Flow();
        equipmentButtons.Controls.Add(Button("Add Equipment", (_, _) => EditEquipmentItem(null)));
        equipmentButtons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedEquipment()));
        equipmentButtons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedEquipment()));
        panel.Controls.Add(equipmentButtons);

        panel.Controls.Add(Section("Passive Skills"));
        passiveSkillList = new ListBox { Width = 760, Height = 160 };
        panel.Controls.Add(passiveSkillList);
        var passiveButtons = Flow();
        passiveButtons.Controls.Add(Button("Add", (_, _) => EditCombatPassive(null)));
        passiveButtons.Controls.Add(Button("Edit", (_, _) => EditSelectedAbility(passiveSkillList, current.CombatPassives, false)));
        passiveButtons.Controls.Add(Button("Delete", (_, _) => DeleteSelectedAbility(passiveSkillList, current.CombatPassives)));
        panel.Controls.Add(passiveButtons);

        panel.Controls.Add(Section("Combat Abilities"));
        combatActionList = new ListBox { Width = 760, Height = 240 };
        panel.Controls.Add(combatActionList);
        var actionButtons = Flow();
        actionButtons.Controls.Add(Button("Add Regular", (_, _) => EditCombatAction(null, "regular")));
        actionButtons.Controls.Add(Button("Add Special", (_, _) => EditCombatAction(null, "special")));
        actionButtons.Controls.Add(Button("Add Signature", (_, _) => EditCombatAction(null, "signature")));
        actionButtons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedCombatAction()));
        actionButtons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedAbility(combatActionList, current.CombatActions)));
        panel.Controls.Add(actionButtons);
        return panel;
    }

    private Control BuildEnemySuiteTab()
    {
        enemySuiteTabs = new TabControl { Dock = DockStyle.Fill };
        enemySuiteTabs.TabPages.Add(Tab("Enemies", BuildEnemyCategoryTab("enemy", "Enemies")));
        enemySuiteTabs.TabPages.Add(Tab("Bosses", BuildEnemyCategoryTab("boss", "Bosses")));
        enemySuiteTabs.TabPages.Add(Tab("NPCs", BuildEnemyCategoryTab("npc", "NPCs")));
        enemySuiteTabs.SelectedIndexChanged += (_, _) => RefreshActiveCharacterDisplay();
        return enemySuiteTabs;
    }

    private Control BuildEnemyCategoryTab(string category, string title)
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(Tab("Sheets", BuildEnemyRosterTab(category, title)));
        tabs.TabPages.Add(Tab("Profile", BuildEnemyProfileTab(category, title, category == "npc")));
        if (category == "npc")
        {
            tabs.TabPages.Add(Tab("Stats", BuildEnemyStatsTab(category)));
            tabs.TabPages.Add(Tab("Abilities", BuildEnemyAbilitiesTab(category)));
        }
        tabs.TabPages.Add(Tab("Combat", BuildEnemyCombatTab(category)));
        tabs.SelectedIndexChanged += (_, _) =>
        {
            SaveSelectedEnemyFromFields(category, false);
            RefreshEnemyEditor(category);
            RefreshActiveCharacterDisplay();
        };
        return tabs;
    }

    private Control BuildEnemyRosterTab(string category, string title)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 1,
            Padding = new Padding(14)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        enemyLists[category] = list;
        list.SelectedIndexChanged += (_, _) =>
        {
            if (refreshingEnemyLists)
            {
                return;
            }
            RefreshEnemyEditor(category);
            RefreshActiveCharacterDisplay();
        };
        panel.Controls.Add(list, 0, 0);
        return panel;
    }

    private Control BuildEnemyProfileTab(string category, string title, bool fullProfile)
    {
        var panel = StackScroll();
        panel.Controls.Add(Section($"{SingularTitle(title)} Profile"));
        var picture = PortraitBox();
        enemyPictureBoxes[category] = picture;
        panel.Controls.Add(BuildPictureEditor(
            picture,
            (_, _) => ChooseEnemyPicture(category),
            (_, _) => PasteEnemyPicture(category),
            (_, _) => ClearEnemyPicture(category)));

        enemyNameBoxes[category] = new TextBox { Width = 420 };
        enemyLevelBoxes[category] = NumberBox(1, 6);
        enemyMaxHpBoxes[category] = NumberBox(0, 99999);
        enemyCurrentHpBoxes[category] = NumberBox(0, 99999);
        enemyStatusBoxes[category] = new TextBox { Width = 420 };
        enemyNotesBoxes[category] = new TextBox { Width = 680, Height = 140, Multiline = true, ScrollBars = ScrollBars.Vertical };

        panel.Controls.Add(Field("Name", enemyNameBoxes[category]));
        panel.Controls.Add(Field("Level", enemyLevelBoxes[category]));
        panel.Controls.Add(Field("Max HP", enemyMaxHpBoxes[category]));
        panel.Controls.Add(Field("Current HP", enemyCurrentHpBoxes[category]));
        panel.Controls.Add(Field("Status", enemyStatusBoxes[category]));
        panel.Controls.Add(Field("Notes", enemyNotesBoxes[category]));

        if (fullProfile)
        {
            panel.Controls.Add(Section("NPC Roleplay Profile"));
            var profileMap = new Dictionary<string, TextBox>();
            foreach (string key in CharacterProfile.ProfileKeys.Where(key => key != "Name"))
            {
                var box = new TextBox { Width = 520 };
                profileMap[key] = box;
                panel.Controls.Add(Field(key, box));
            }
            enemyProfileBoxes[category] = profileMap;
        }

        panel.Controls.Add(Button("Save Profile", (_, _) => SaveSelectedEnemyFromFields(category, true)));
        return panel;
    }

    private Control BuildEnemyStatsTab(string category)
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("NPC Stats"));
        var stats = new Dictionary<string, NumericUpDown>();
        foreach (string stat in StatKeys)
        {
            var box = NumberBox(0, 10);
            stats[stat] = box;
            panel.Controls.Add(Field(stat, box));
        }
        enemyStatBoxes[category] = stats;
        panel.Controls.Add(Button("Save Stats", (_, _) => SaveSelectedEnemyFromFields(category, true)));
        return panel;
    }

    private Control BuildEnemyAbilitiesTab(string category)
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("NPC Active And Passive Abilities"));
        var list = new ListBox { Width = 760, Height = 240 };
        enemySheetAbilityLists[category] = list;
        panel.Controls.Add(list);

        var buttons = Flow();
        buttons.Controls.Add(Button("Add Active", (_, _) => EditEnemySheetAbility(category, null, "active")));
        buttons.Controls.Add(Button("Add Passive", (_, _) => EditEnemySheetAbility(category, null, "passive")));
        buttons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedEnemySheetAbility(category)));
        buttons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedEnemyAbility(category, list, SelectedEnemy(category)?.SheetAbilities)));
        panel.Controls.Add(buttons);
        return panel;
    }

    private Control BuildEnemyCombatTab(string category)
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Combat Profile"));
        enemyAffinityBoxes[category] = DropDown(Elements);
        enemyResistanceChecks[category] = ElementChecklist();
        enemyWeaknessChecks[category] = ElementChecklist();
        panel.Controls.Add(Field("Elemental Affinity", enemyAffinityBoxes[category]));
        panel.Controls.Add(Field("Resistances", enemyResistanceChecks[category]));
        panel.Controls.Add(Field("Weaknesses", enemyWeaknessChecks[category]));
        panel.Controls.Add(Button("Save Combat Profile", (_, _) => SaveSelectedEnemyFromFields(category, true)));

        panel.Controls.Add(Section("Equipment"));
        var equipmentList = new ListBox { Width = 760, Height = 180 };
        enemyEquipmentLists[category] = equipmentList;
        panel.Controls.Add(equipmentList);
        var equipmentButtons = Flow();
        equipmentButtons.Controls.Add(Button("Add Equipment", (_, _) => EditEnemyEquipmentItem(category, null)));
        equipmentButtons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedEnemyEquipment(category)));
        equipmentButtons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedEnemyEquipment(category)));
        panel.Controls.Add(equipmentButtons);

        panel.Controls.Add(Section("Passive Skills"));
        var passiveList = new ListBox { Width = 760, Height = 160 };
        enemyPassiveLists[category] = passiveList;
        panel.Controls.Add(passiveList);
        var passiveButtons = Flow();
        passiveButtons.Controls.Add(Button("Add", (_, _) => EditEnemyCombatPassive(category, null)));
        passiveButtons.Controls.Add(Button("Edit", (_, _) => EditSelectedEnemyCombatPassive(category)));
        passiveButtons.Controls.Add(Button("Delete", (_, _) => DeleteSelectedEnemyAbility(category, passiveList, SelectedEnemy(category)?.CombatPassives)));
        panel.Controls.Add(passiveButtons);

        panel.Controls.Add(Section("Combat Abilities"));
        var actionList = new ListBox { Width = 760, Height = 240 };
        enemyCombatActionLists[category] = actionList;
        panel.Controls.Add(actionList);
        var actionButtons = Flow();
        actionButtons.Controls.Add(Button("Add Regular", (_, _) => EditEnemyCombatAction(category, null, "regular")));
        actionButtons.Controls.Add(Button("Add Special", (_, _) => EditEnemyCombatAction(category, null, "special")));
        actionButtons.Controls.Add(Button("Add Signature", (_, _) => EditEnemyCombatAction(category, null, "signature")));
        actionButtons.Controls.Add(Button("Edit Selected", (_, _) => EditSelectedEnemyCombatAction(category)));
        actionButtons.Controls.Add(Button("Delete Selected", (_, _) => DeleteSelectedEnemyAbility(category, actionList, SelectedEnemy(category)?.CombatActions)));
        panel.Controls.Add(actionButtons);
        return panel;
    }

    private Control BuildBattleTab()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(10)
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));

        var controls = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 10,
            AutoScroll = true
        };
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 28));
        controls.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 36));

        controls.Controls.Add(Section("Battle Runner"), 0, 0);
        controls.Controls.Add(TextLine("Top of the order is active. Next Turn moves the active entry to the bottom."), 0, 1);

        battleCharacterBox = DropDown(CharacterBattleLabels());
        battleEnemyBox = DropDown(EnemyBattleLabels());
        var addGrid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, RowCount = 1, Height = 58 };
        addGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        addGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        addGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        addGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        addGrid.Controls.Add(CompactField("Character", battleCharacterBox), 0, 0);
        addGrid.Controls.Add(FillButton("Add", (_, _) => AddSelectedCharacterToBattle()), 1, 0);
        addGrid.Controls.Add(CompactField("Enemy/NPC/Boss", battleEnemyBox), 2, 0);
        addGrid.Controls.Add(FillButton("Add", (_, _) => AddSelectedEnemyToBattle()), 3, 0);
        controls.Controls.Add(addGrid, 0, 2);

        battleList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed };
        battleList.DrawItem += DrawBattleParticipantItem;
        battleList.SelectedIndexChanged += (_, _) => RefreshBattleDetails();
        controls.Controls.Add(battleList, 0, 3);

        var orderButtons = Flow();
        orderButtons.Dock = DockStyle.Fill;
        orderButtons.Controls.Add(Button("Move Up", (_, _) => MoveBattleParticipant(-1)));
        orderButtons.Controls.Add(Button("Move Down", (_, _) => MoveBattleParticipant(1)));
        orderButtons.Controls.Add(Button("Next Turn", (_, _) => NextBattleTurn()));
        orderButtons.Controls.Add(Button("Edit HP/Status", (_, _) => EditSelectedBattleStats()));
        orderButtons.Controls.Add(Button("Remove", (_, _) => RemoveBattleParticipant()));
        orderButtons.Controls.Add(Button("Clear Battle", (_, _) => ClearBattle()));
        controls.Controls.Add(orderButtons, 0, 4);

        activeTurnLabel = TextLine("");
        activeTurnLabel.Font = new Font(activeTurnLabel.Font, FontStyle.Bold);
        controls.Controls.Add(activeTurnLabel, 0, 5);
        controls.Controls.Add(Section("Active Abilities"), 0, 6);

        activeAbilityList = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
        controls.Controls.Add(activeAbilityList, 0, 7);

        battleTargetBox = DropDown(BattleTargetLabels());
        battleTargetBox.SelectedIndexChanged += (_, _) => RefreshBattleSideDisplays();
        battleRangeBox = DropDown(["Melee", "Short", "Distance", "Long"]);
        battleSituationalBox = NumberBox(-999, 999);
        battleResultBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        var actionGrid = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 4, RowCount = 1, Height = 58 };
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        actionGrid.Controls.Add(CompactField("Target", battleTargetBox), 0, 0);
        actionGrid.Controls.Add(CompactField("Range", battleRangeBox), 1, 0);
        actionGrid.Controls.Add(CompactField("Modifier", battleSituationalBox), 2, 0);
        actionGrid.Controls.Add(FillButton("Use Ability", (_, _) => UseSelectedBattleAbility()), 3, 0);
        controls.Controls.Add(actionGrid, 0, 8);
        controls.Controls.Add(battleResultBox, 0, 9);
        shell.Controls.Add(controls, 0, 0);

        shell.Controls.Add(BuildBattleProfileCard("Target", out battleTargetPicture, out battleTargetName, out battleTargetProfile), 1, 0);
        return shell;
    }

    private Control BuildBattleProfileCard(string title, out PictureBox picture, out Label name, out TextBox profile)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        picture = new PictureBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 250, 252),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        name = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(FontFamily.GenericSansSerif, 10, FontStyle.Bold)
        };
        profile = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical
        };

        layout.Controls.Add(picture, 0, 0);
        layout.Controls.Add(name, 0, 1);
        layout.Controls.Add(profile, 0, 2);
        group.Controls.Add(layout);
        return group;
    }

    private static PictureBox PortraitBox() => new()
    {
        Dock = DockStyle.Fill,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.FromArgb(248, 250, 252),
        SizeMode = PictureBoxSizeMode.Zoom
    };

    private static TableLayoutPanel BuildPictureEditor(PictureBox picture, EventHandler upload, EventHandler paste, EventHandler clear)
    {
        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = 2,
            Height = 250,
            Margin = new Padding(0, 0, 0, 8)
        };
        editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        editor.Controls.Add(picture, 0, 0);

        var buttons = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        buttons.Controls.Add(FillButton("Upload", upload), 0, 0);
        buttons.Controls.Add(FillButton("Paste", paste), 1, 0);
        buttons.Controls.Add(FillButton("Clear", clear), 2, 0);
        editor.Controls.Add(buttons, 0, 1);
        return editor;
    }

    private void DrawBattleParticipantItem(object? sender, DrawItemEventArgs eventArgs)
    {
        if (eventArgs.Index < 0)
        {
            return;
        }

        string text = battleList.Items[eventArgs.Index]?.ToString() ?? "";
        BattleParticipant? participant = eventArgs.Index < battleOrder.Count ? battleOrder[eventArgs.Index] : null;
        bool selected = (eventArgs.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color background = selected ? SystemColors.Highlight : battleList.BackColor;
        Color foreground = selected ? SystemColors.HighlightText : battleList.ForeColor;

        if (participant is not null && participant.MaxHp > 0)
        {
            if (participant.CurrentHp <= 0)
            {
                background = Color.FromArgb(255, 199, 206);
                foreground = Color.FromArgb(120, 0, 0);
            }
            else if (participant.CurrentHp * 4 <= participant.MaxHp)
            {
                background = Color.FromArgb(255, 242, 204);
                foreground = Color.FromArgb(96, 64, 0);
            }
        }

        using var backgroundBrush = new SolidBrush(background);
        eventArgs.Graphics.FillRectangle(backgroundBrush, eventArgs.Bounds);
        TextRenderer.DrawText(
            eventArgs.Graphics,
            text,
            eventArgs.Font ?? battleList.Font,
            eventArgs.Bounds,
            foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        if (selected)
        {
            ControlPaint.DrawFocusRectangle(eventArgs.Graphics, eventArgs.Bounds);
        }
    }

    private Control BuildRollsTab()
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Stat And Skill Checks"));
        rollCheckBox = DropDown(CheckLabels());
        var target = NumberBox(-999, 999);
        target.Value = 30;
        var modifier = NumberBox(-999, 999);
        var advantage = DropDown(["Normal", "Advantage", "Disadvantage"]);
        var result = new TextBox { Width = 760, Height = 150, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        panel.Controls.Add(Field("Check", rollCheckBox));
        panel.Controls.Add(Field("Difficulty / Target", target));
        panel.Controls.Add(Field("Modifier", modifier));
        panel.Controls.Add(Field("Advantage", advantage));
        panel.Controls.Add(Button("Roll Check", (_, _) =>
        {
            int value = ReadCheckValue(rollCheckBox.SelectedIndex);
            result.Text = RollCheck(rollCheckBox.Text, value, (int)target.Value, (int)modifier.Value, advantage.Text);
        }));
        panel.Controls.Add(result);

        panel.Controls.Add(Section("Use Combat Ability"));
        actionRollBox = DropDown(CombatActionLabels());
        var evasion = NumberBox(0, 999);
        evasion.Value = 10;
        var situational = NumberBox(-999, 999);
        var actionResult = new TextBox { Width = 760, Height = 170, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
        panel.Controls.Add(Field("Ability", actionRollBox));
        panel.Controls.Add(Field("Target Evasion", evasion));
        panel.Controls.Add(Field("Situational Modifier", situational));
        panel.Controls.Add(Button("Use Ability", (_, _) =>
        {
            if (current.CombatActions.Count == 0)
            {
                actionResult.Text = "No combat abilities saved.";
                return;
            }
            actionResult.Text = UseCombatAbility(current.CombatActions[Math.Max(0, actionRollBox.SelectedIndex)], (int)evasion.Value, (int)situational.Value);
        }));
        panel.Controls.Add(actionResult);
        return panel;
    }

    private Control BuildSheetTab()
    {
        var panel = StackScroll();
        panel.Controls.Add(Section("Visual Character Sheet"));
        sheetBox = new TextBox
        {
            Width = 860,
            Height = 520,
            Multiline = true,
            ReadOnly = true,
            Font = new Font(FontFamily.GenericMonospace, 10),
            ScrollBars = ScrollBars.Both,
            WordWrap = false
        };
        panel.Controls.Add(sheetBox);
        var buttons = Flow();
        buttons.Controls.Add(Button("Refresh", (_, _) => RefreshSheet()));
        buttons.Controls.Add(Button("Save Text", (_, _) => SaveSheetText()));
        buttons.Controls.Add(Button("Save Image", (_, _) => SaveSheetImage()));
        panel.Controls.Add(buttons);
        return panel;
    }

    private void RefreshAll()
    {
        RefreshCharacterList();
        RefreshProfile();
        RefreshActiveCharacterDisplay();
        RefreshStatsAndSkills();
        RefreshAbilities();
        RefreshCombat();
        RefreshEnemies();
        RefreshBattle();
        RefreshRolls();
        RefreshSheet();
    }

    private void RefreshCharacterList()
    {
        refreshingCharacterList = true;
        int selected = characters.IndexOf(current);
        characterList.Items.Clear();
        foreach (CharacterProfile character in characters)
        {
            characterList.Items.Add($"{character.Name} ({character.Type})");
        }
        if (selected >= 0 && selected < characterList.Items.Count)
        {
            characterList.SelectedIndex = selected;
        }
        refreshingCharacterList = false;
    }

    private void RefreshProfile()
    {
        typeBox.SelectedItem = current.Type;
        foreach (string key in CharacterProfile.ProfileKeys)
        {
            if (profileBoxes.TryGetValue(key, out TextBox? box))
            {
                box.Text = current.Profile.GetValueOrDefault(key, "");
            }
        }
        RefreshProfilePicture();
    }

    private void RefreshActiveCharacterDisplay()
    {
        if (BattleTabIsActive())
        {
            BattleParticipant? active = battleOrder.Count > 0 ? battleOrder[0] : null;
            PopulateSidebarBattleParticipant(active);
            return;
        }
        if (EnemyTabIsActive())
        {
            PopulateSidebarEnemy(SelectedEnemy(ActiveEnemyCategory()));
            return;
        }

        activeSidebarCaption.Text = "Active Character";
        activeCharacterName.Text = current.Name;
        activeCharacterProfile.Text = BuildActiveCharacterProfileText();

        SetPictureImage(activeCharacterPicture, current.PicturePath);
    }

    private bool BattleTabIsActive() => mainTabs.TabCount > 0 && mainTabs.SelectedTab?.Text == "Battle";
    private bool EnemyTabIsActive() => mainTabs.TabCount > 0 && mainTabs.SelectedTab?.Text == "Enemies";

    private string ActiveEnemyCategory()
    {
        string title = enemySuiteTabs.SelectedTab?.Text ?? "Enemies";
        return title.Equals("Bosses", StringComparison.OrdinalIgnoreCase)
            ? "boss"
            : title.Equals("NPCs", StringComparison.OrdinalIgnoreCase) ? "npc" : "enemy";
    }

    private void PopulateSidebarBattleParticipant(BattleParticipant? participant)
    {
        activeSidebarCaption.Text = "Active Turn";

        if (participant is null)
        {
            ClearPictureImage(activeCharacterPicture);
            activeCharacterName.Text = "No Active Turn";
            activeCharacterProfile.Text = "Add characters, enemies, bosses, or NPCs to start a battle.";
            return;
        }

        activeCharacterName.Text = participant.Name;
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            if (character is not null)
            {
                SetPictureImage(activeCharacterPicture, character.PicturePath);
            }
            else
            {
                ClearPictureImage(activeCharacterPicture);
            }
        }
        else
        {
            EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
            if (enemy is not null)
            {
                SetPictureImage(activeCharacterPicture, enemy.PicturePath);
            }
            else
            {
                ClearPictureImage(activeCharacterPicture);
            }
        }
        activeCharacterProfile.Text = BattleProfileText(participant);
    }

    private void PopulateSidebarEnemy(EnemyProfile? enemy)
    {
        activeSidebarCaption.Text = "Selected Sheet";

        if (enemy is null)
        {
            ClearPictureImage(activeCharacterPicture);
            activeCharacterName.Text = $"No {LabelCase(ActiveEnemyCategory())}";
            activeCharacterProfile.Text = "Choose a sheet from the list, or use the top menu to add or import one.";
            return;
        }

        SetPictureImage(activeCharacterPicture, enemy.PicturePath);
        activeCharacterName.Text = enemy.Name;
        activeCharacterProfile.Text = BuildEnemySidebarText(enemy);
    }

    private string BuildEnemySidebarText(EnemyProfile enemy)
    {
        var builder = new StringBuilder();
        builder.AppendLine(LabelCase(EnemyCategory(enemy)));
        builder.AppendLine($"Level: {enemy.Level}");
        builder.AppendLine($"HP: {enemy.CurrentHp}/{enemy.MaxHp}");
        builder.AppendLine($"Status: {EmptyAsNone(enemy.Status)}");
        if (!string.IsNullOrWhiteSpace(enemy.Notes))
        {
            builder.AppendLine($"Notes: {enemy.Notes}");
        }
        AppendProfileSummary(builder, enemy.Profile, "Name");
        AppendBattleTraits(builder, enemy.Affinity, enemy.Resistances, enemy.Weaknesses);
        builder.AppendLine($"Stats: {string.Join("  ", StatKeys.Select(stat => $"{stat} {enemy.Stats.GetValueOrDefault(stat, 0)}"))}");
        return builder.ToString().Trim();
    }

    private string BuildActiveCharacterProfileText()
    {
        var builder = new StringBuilder();
        builder.AppendLine(current.Type);
        builder.AppendLine($"Level: {current.Level}");
        builder.AppendLine();
        foreach (string key in CharacterProfile.ProfileKeys.Where(key => key != "Name"))
        {
            string value = current.Profile.GetValueOrDefault(key, "");
            if (!string.IsNullOrWhiteSpace(value))
            {
                builder.AppendLine($"{key}: {value}");
            }
        }
        return builder.ToString().Trim();
    }

    private void RefreshProfilePicture()
    {
        SetPictureImage(profilePicture, current.PicturePath);
    }

    private void RefreshStatsAndSkills()
    {
        refreshingStatsAndSkills = true;
        if (levelBox.Items.Count > 0)
        {
            levelBox.SelectedIndex = Math.Max(0, Math.Min(5, current.Level - 1));
            levelBox.Enabled = current.ProgressionMode == "creation";
        }
        CapSkillDraftToBudget("");

        bool statsEditable = current.ProgressionMode is "creation" or "level-up";
        foreach (string stat in StatKeys)
        {
            if (statBoxes.TryGetValue(stat, out NumericUpDown? box))
            {
                box.Value = current.Stats.GetValueOrDefault(stat, 0);
                box.Enabled = statsEditable;
            }
        }

        foreach (SkillDef skill in Skills)
        {
            if (trainedBoxes.TryGetValue(skill.Key, out CheckBox? trained))
            {
                trained.Checked = current.TrainedSkills.Contains(skill.Key);
                trained.Enabled = current.ProgressionMode == "creation";
            }
            if (skillPointBoxes.TryGetValue(skill.Key, out NumericUpDown? points))
            {
                points.Value = current.SkillDraft.GetValueOrDefault(skill.Key, 0);
                points.Enabled = SkillDraftIsEditable();
            }
            if (skillLabels.TryGetValue(skill.Key, out Label? label))
            {
                int permanent = current.SkillBonuses.GetValueOrDefault(skill.Key, 0);
                int draft = SkillDraftIsEditable() ? current.SkillDraft.GetValueOrDefault(skill.Key, 0) : 0;
                string extra = current.TrainedSkills.Contains(skill.Key) ? " trained" : "";
                if (permanent > 0) extra += $" +{permanent} level-up";
                if (draft > 0) extra += $" +{draft} draft";
                label.Text = $"Value: {SkillValue(skill)}{extra}";
            }
        }

        int skillBudget = CurrentSkillDraftBudget();
        statBudget.Text = skillBudget > 0
            ? $"Stat total: {StatTotal()} / {StatBudget()}   Skill points: {SkillDraftSpent()} / {skillBudget}"
            : $"Stat total: {StatTotal()} / {StatBudget()}";
        progression.Text = ProgressionSummary();
        refreshingStatsAndSkills = false;
    }

    private void CapStatsToBudget(string preferredStat)
    {
        foreach (string stat in StatKeys)
        {
            int floor = StatFloor(stat);
            int value = current.Stats.GetValueOrDefault(stat, 0);
            current.Stats[stat] = Math.Max(floor, Math.Min(10, value));
        }

        int excess = StatTotal() - StatBudget();
        if (excess <= 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(preferredStat))
        {
            ReduceStat(preferredStat, ref excess);
        }

        foreach (string stat in StatKeys.Reverse())
        {
            if (excess <= 0)
            {
                break;
            }
            ReduceStat(stat, ref excess);
        }
    }

    private int StatFloor(string stat) => current.ProgressionMode == "level-up"
        ? current.BaseStats.GetValueOrDefault(stat, 0)
        : 0;

    private void ReduceStat(string stat, ref int excess)
    {
        int value = current.Stats.GetValueOrDefault(stat, 0);
        int available = Math.Max(0, value - StatFloor(stat));
        int reduction = Math.Min(excess, available);
        if (reduction <= 0)
        {
            return;
        }

        current.Stats[stat] = value - reduction;
        excess -= reduction;
    }

    private void CapSkillDraftToBudget(string preferredSkill)
    {
        int budget = CurrentSkillDraftBudget();
        foreach (SkillDef skill in Skills)
        {
            int value = current.SkillDraft.GetValueOrDefault(skill.Key, 0);
            current.SkillDraft[skill.Key] = Math.Max(0, value);
        }

        int excess = SkillDraftSpent() - budget;
        if (excess <= 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(preferredSkill))
        {
            ReduceSkillDraft(preferredSkill, ref excess);
        }

        foreach (SkillDef skill in Skills.Reverse())
        {
            if (excess <= 0)
            {
                break;
            }
            ReduceSkillDraft(skill.Key, ref excess);
        }
    }

    private void ReduceSkillDraft(string skillKey, ref int excess)
    {
        int value = current.SkillDraft.GetValueOrDefault(skillKey, 0);
        int reduction = Math.Min(excess, value);
        if (reduction <= 0)
        {
            return;
        }

        current.SkillDraft[skillKey] = value - reduction;
        excess -= reduction;
    }

    private void RefreshAbilities()
    {
        sheetAbilityList.Items.Clear();
        foreach (Ability ability in current.SheetAbilities)
        {
            sheetAbilityList.Items.Add($"{LabelCase(ability.Category)}: {ability.Name} - {AbilityModifierSummary(ability)} - {ability.Description}");
        }
    }

    private void RefreshCombat()
    {
        affinityBox.SelectedItem = current.Affinity;
        SetCheckedElements(resistancesBox, current.Resistances);
        SetCheckedElements(weaknessesBox, current.Weaknesses);

        equipmentList.Items.Clear();
        foreach (EquipmentItem item in current.EquipmentItems)
        {
            equipmentList.Items.Add(EquipmentLabel(item));
        }

        passiveSkillList.Items.Clear();
        foreach (Ability passive in current.CombatPassives)
        {
            passiveSkillList.Items.Add($"{passive.Name}: {AbilityModifierSummary(passive)} - {passive.Description}");
        }

        combatActionList.Items.Clear();
        foreach (Ability action in current.CombatActions)
        {
            combatActionList.Items.Add($"{LabelCase(action.Category)}: {action.Name} | {AbilityDamageLabel(action)} Dmg | {action.Element} {action.TargetType}/{action.RangeType} | Status: {AbilityStatusSummary(action)}");
        }
    }

    private void RefreshEnemies()
    {
        refreshingEnemyLists = true;
        foreach ((string category, ListBox list) in enemyLists)
        {
            int previous = list.SelectedIndex;
            list.Items.Clear();
            foreach (EnemyProfile enemy in EnemiesForCategory(category))
            {
                list.Items.Add($"{enemy.Name} | HP {enemy.CurrentHp}/{enemy.MaxHp} | Status: {EmptyAsNone(enemy.Status)}");
            }
            if (previous >= 0 && previous < list.Items.Count)
            {
                list.SelectedIndex = previous;
            }
        }
        refreshingEnemyLists = false;

        foreach (string category in enemyLists.Keys.ToList())
        {
            RefreshEnemyEditor(category);
        }
    }

    private void RefreshBattle()
    {
        BattleParticipant? selectedTarget = battleTargetBox.SelectedIndex >= 0 && battleTargetBox.SelectedIndex < battleOrder.Count
            ? battleOrder[battleTargetBox.SelectedIndex]
            : null;
        ReplaceItems(battleCharacterBox, CharacterBattleLabels());
        ReplaceItems(battleEnemyBox, EnemyBattleLabels());
        ReplaceItems(battleTargetBox, BattleTargetLabels());
        if (battleOrder.Count > 0 && battleTargetBox.Items.Count > 0)
        {
            int targetIndex = selectedTarget is null
                ? -1
                : battleOrder.FindIndex(participant => participant.Kind == selectedTarget.Kind && participant.SourceId == selectedTarget.SourceId);
            if (targetIndex < 0 || (targetIndex == 0 && battleOrder.Count > 1))
            {
                targetIndex = battleOrder.Count > 1 ? 1 : 0;
            }
            battleTargetBox.SelectedIndex = targetIndex;
        }

        battleList.Items.Clear();
        for (int index = 0; index < battleOrder.Count; index += 1)
        {
            BattleParticipant participant = battleOrder[index];
            string marker = index == 0 ? "ACTIVE  " : "        ";
            battleList.Items.Add($"{marker}{participant.Name} | HP {participant.CurrentHp}/{participant.MaxHp} | Status: {EmptyAsNone(participant.Status)}");
        }

        if (battleList.Items.Count > 0 && battleList.SelectedIndex < 0)
        {
            battleList.SelectedIndex = 0;
        }
        RefreshBattleDetails();
    }

    private void RefreshRolls()
    {
        ReplaceItems(rollCheckBox, CheckLabels());
        ReplaceItems(actionRollBox, CombatActionLabels());
    }

    private void RefreshSheet()
    {
        sheetBox.Text = BuildSheetText();
    }

    private void SaveCurrentFromFields()
    {
        if (typeBox.SelectedItem is string type)
        {
            current.Type = type;
        }
        foreach (string key in CharacterProfile.ProfileKeys)
        {
            if (profileBoxes.TryGetValue(key, out TextBox? box))
            {
                current.Profile[key] = box.Text;
            }
        }
        foreach (string stat in StatKeys)
        {
            if (statBoxes.TryGetValue(stat, out NumericUpDown? box))
            {
                current.Stats[stat] = (int)box.Value;
            }
        }
        if (current.ProgressionMode == "creation")
        {
            current.TrainedSkills.Clear();
            foreach (SkillDef skill in Skills)
            {
                if (trainedBoxes.TryGetValue(skill.Key, out CheckBox? box) && box.Checked)
                {
                    current.TrainedSkills.Add(skill.Key);
                }
            }
        }
        if (SkillDraftIsEditable())
        {
            foreach (SkillDef skill in Skills)
            {
                if (skillPointBoxes.TryGetValue(skill.Key, out NumericUpDown? box))
                {
                    current.SkillDraft[skill.Key] = (int)box.Value;
                }
            }
            CapSkillDraftToBudget("");
        }

        current.Affinity = affinityBox.SelectedItem as string ?? "";
        current.Resistances = CheckedElements(resistancesBox);
        current.Weaknesses = CheckedElements(weaknessesBox);
    }

    private void SaveCurrent()
    {
        SaveCurrentFromFields();
        SyncBattleParticipantsFromSources();
        SaveState();
        RefreshAll();
        SetStatus($"Saved {current.Name}.");
    }

    private void LoadState()
    {
        try
        {
            if (File.Exists(storagePath))
            {
                AppState? state = JsonSerializer.Deserialize<AppState>(File.ReadAllText(storagePath));
                characters.Clear();
                enemies.Clear();
                characters.AddRange(state?.Characters ?? []);
                enemies.AddRange(state?.Enemies ?? []);
                return;
            }

            if (File.Exists(legacyCharacterPath))
            {
                characters.Clear();
                characters.AddRange(JsonSerializer.Deserialize<List<CharacterProfile>>(File.ReadAllText(legacyCharacterPath)) ?? []);
            }
        }
        catch
        {
            characters.Clear();
            enemies.Clear();
        }
    }

    private void SaveState()
    {
        Directory.CreateDirectory(appDirectory);
        var state = new AppState
        {
            Characters = characters,
            Enemies = enemies
        };
        File.WriteAllText(storagePath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }

    private void NewCharacter()
    {
        SaveCurrentFromFields();
        current = CharacterProfile.Blank();
        characters.Add(current);
        SaveCurrent();
    }

    private void CopyCurrentCharacter()
    {
        SaveCurrentFromFields();
        CharacterProfile copy = current.Clone();
        RegenerateCharacterIds(copy);
        copy.Profile["Name"] = $"{current.Name} Copy";
        characters.Add(copy);
        current = copy;
        SaveCurrent();
        SetStatus($"Copied {copy.Name}.");
    }

    private void DeleteCharacter()
    {
        if (MessageBox.Show($"Delete {current.Name}?", "Delete Character", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        characters.Remove(current);
        if (characters.Count == 0)
        {
            characters.Add(CharacterProfile.Blank());
        }
        current = characters[0];
        SaveCurrent();
    }

    private void ChooseProfilePicture()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            current.PicturePath = CopyPictureIntoAppStorage(dialog.FileName, $"character-{current.Id}");
            SaveCurrentFromFields();
            SaveState();
            RefreshProfile();
            SetStatus("Character picture saved.");
        }
        catch (Exception error)
        {
            SetStatus($"Character picture could not be saved: {error.Message}");
        }
    }

    private void PasteProfilePicture()
    {
        if (!Clipboard.ContainsImage())
        {
            SetStatus("Clipboard does not contain an image.");
            return;
        }

        using Image? image = Clipboard.GetImage();
        if (image is null)
        {
            SetStatus("Clipboard image could not be read.");
            return;
        }

        try
        {
            current.PicturePath = SavePictureIntoAppStorage(image, $"character-{current.Id}");
            SaveCurrentFromFields();
            SaveState();
            RefreshProfile();
            SetStatus("Pasted character picture saved.");
        }
        catch (Exception error)
        {
            SetStatus($"Pasted character picture could not be saved: {error.Message}");
        }
    }

    private void ClearProfilePicture()
    {
        current.PicturePath = "";
        SaveCurrentFromFields();
        SaveState();
        RefreshProfile();
        SetStatus("Character picture cleared.");
    }

    private void ChooseEnemyPicture(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            enemy.PicturePath = CopyPictureIntoAppStorage(dialog.FileName, $"{category}-{enemy.Id}");
            SaveSelectedEnemyFromFields(category, false);
            RefreshEnemyEditor(category);
            RefreshBattleSideDisplays();
            SetStatus($"{LabelCase(category)} picture saved.");
        }
        catch (Exception error)
        {
            SetStatus($"{LabelCase(category)} picture could not be saved: {error.Message}");
        }
    }

    private void PasteEnemyPicture(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }
        if (!Clipboard.ContainsImage())
        {
            SetStatus("Clipboard does not contain an image.");
            return;
        }

        using Image? image = Clipboard.GetImage();
        if (image is null)
        {
            SetStatus("Clipboard image could not be read.");
            return;
        }

        try
        {
            enemy.PicturePath = SavePictureIntoAppStorage(image, $"{category}-{enemy.Id}");
            SaveSelectedEnemyFromFields(category, false);
            RefreshEnemyEditor(category);
            RefreshBattleSideDisplays();
            SetStatus($"Pasted {LabelCase(category)} picture saved.");
        }
        catch (Exception error)
        {
            SetStatus($"Pasted {LabelCase(category)} picture could not be saved: {error.Message}");
        }
    }

    private void ClearEnemyPicture(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        enemy.PicturePath = "";
        SaveSelectedEnemyFromFields(category, false);
        RefreshEnemyEditor(category);
        RefreshBattleSideDisplays();
        SetStatus($"{LabelCase(category)} picture cleared.");
    }

    private void ShowAppHelp()
    {
        using var dialog = new HelpDialog(BuildHelpText());
        dialog.ShowDialog(this);
    }

    private void NewEnemy(string category)
    {
        var enemy = EnemyProfile.Blank();
        enemy.Category = category;
        enemy.Name = $"Blank {LabelCase(category)}";
        enemies.Add(enemy);
        SaveState();
        RefreshAll();
        SelectEnemy(category, enemy.Id);
        SetStatus($"Created {enemy.Name}.");
    }

    private void CopySelectedEnemy(string category)
    {
        SaveSelectedEnemyFromFields(category, false);
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        EnemyProfile copy = enemy.Clone();
        RegenerateEnemyIds(copy);
        copy.Category = category;
        copy.Name = $"{enemy.Name} Copy";
        copy.Profile["Name"] = copy.Name;
        enemies.Add(copy);
        SaveState();
        RefreshAll();
        SelectEnemy(category, copy.Id);
        SetStatus($"Copied {copy.Name}.");
    }

    private void DeleteSelectedEnemy(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            return;
        }
        if (MessageBox.Show($"Delete enemy {enemy.Name}?", "Delete Enemy", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }
        enemies.Remove(enemy);
        battleOrder.RemoveAll(participant => participant.Kind == "enemy" && participant.SourceId == enemy.Id);
        SaveState();
        RefreshAll();
        SetStatus("Enemy deleted.");
    }

    private EnemyProfile? SelectedEnemy(string category)
    {
        if (!enemyLists.TryGetValue(category, out ListBox? list))
        {
            return null;
        }

        List<EnemyProfile> filtered = EnemiesForCategory(category).ToList();
        return list.SelectedIndex >= 0 && list.SelectedIndex < filtered.Count ? filtered[list.SelectedIndex] : null;
    }

    private void SelectEnemy(string category, string id)
    {
        if (!enemyLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }

        List<EnemyProfile> filtered = EnemiesForCategory(category).ToList();
        int index = filtered.FindIndex(enemy => enemy.Id == id);
        if (index >= 0)
        {
            list.SelectedIndex = index;
            RefreshEnemyEditor(category);
        }
    }

    private void RefreshEnemyEditor(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemyNameBoxes.TryGetValue(category, out TextBox? name))
        {
            name.Text = enemy?.Name ?? "";
        }
        if (enemyMaxHpBoxes.TryGetValue(category, out NumericUpDown? maxHp))
        {
            SetNumber(maxHp, enemy?.MaxHp ?? 0);
        }
        if (enemyLevelBoxes.TryGetValue(category, out NumericUpDown? level))
        {
            SetNumber(level, enemy?.Level ?? 1);
        }
        if (enemyCurrentHpBoxes.TryGetValue(category, out NumericUpDown? currentHp))
        {
            SetNumber(currentHp, enemy?.CurrentHp ?? 0);
        }
        if (enemyStatusBoxes.TryGetValue(category, out TextBox? statusBox))
        {
            statusBox.Text = enemy?.Status ?? "";
        }
        if (enemyNotesBoxes.TryGetValue(category, out TextBox? notes))
        {
            notes.Text = enemy?.Notes ?? "";
        }
        if (enemyPictureBoxes.TryGetValue(category, out PictureBox? picture))
        {
            if (enemy is null)
            {
                ClearPictureImage(picture);
            }
            else
            {
                SetPictureImage(picture, enemy.PicturePath);
            }
        }
        if (enemyProfileBoxes.TryGetValue(category, out Dictionary<string, TextBox>? profileMap))
        {
            foreach ((string key, TextBox box) in profileMap)
            {
                box.Text = enemy?.Profile.GetValueOrDefault(key, "") ?? "";
            }
        }
        if (enemyStatBoxes.TryGetValue(category, out Dictionary<string, NumericUpDown>? statMap))
        {
            foreach ((string stat, NumericUpDown box) in statMap)
            {
                SetNumber(box, enemy?.Stats.GetValueOrDefault(stat, 0) ?? 0);
            }
        }
        if (enemyAffinityBoxes.TryGetValue(category, out ComboBox? affinity))
        {
            affinity.SelectedItem = enemy?.Affinity ?? "";
        }
        if (enemyResistanceChecks.TryGetValue(category, out CheckedListBox? resistances))
        {
            SetCheckedElements(resistances, enemy?.Resistances ?? "");
        }
        if (enemyWeaknessChecks.TryGetValue(category, out CheckedListBox? weaknesses))
        {
            SetCheckedElements(weaknesses, enemy?.Weaknesses ?? "");
        }
        if (enemyEquipmentLists.TryGetValue(category, out ListBox? equipment))
        {
            equipment.Items.Clear();
            foreach (EquipmentItem item in enemy?.EquipmentItems ?? [])
            {
                equipment.Items.Add(EquipmentLabel(item));
            }
        }

        RefreshEnemyAbilityLists(category, enemy);
    }

    private void RefreshEnemyAbilityLists(string category, EnemyProfile? enemy)
    {
        if (enemySheetAbilityLists.TryGetValue(category, out ListBox? sheetList))
        {
            sheetList.Items.Clear();
            foreach (Ability ability in enemy?.SheetAbilities ?? [])
            {
                sheetList.Items.Add($"{LabelCase(ability.Category)}: {ability.Name} - {AbilityModifierSummary(ability)} - {ability.Description}");
            }
        }
        if (enemyPassiveLists.TryGetValue(category, out ListBox? passiveList))
        {
            passiveList.Items.Clear();
            foreach (Ability passive in enemy?.CombatPassives ?? [])
            {
                passiveList.Items.Add($"{passive.Name}: {AbilityModifierSummary(passive)} - {passive.Description}");
            }
        }
        if (enemyCombatActionLists.TryGetValue(category, out ListBox? actionList))
        {
            actionList.Items.Clear();
            foreach (Ability action in enemy?.CombatActions ?? [])
            {
                actionList.Items.Add($"{LabelCase(action.Category)}: {action.Name} | {AbilityDamageLabel(action)} Dmg | {action.Element} {action.TargetType}/{action.RangeType} | Status: {AbilityStatusSummary(action)}");
            }
        }
    }

    private void SaveSelectedEnemyFromFields(string category, bool showStatus)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            if (showStatus)
            {
                SetStatus($"Select a {LabelCase(category)} sheet first.");
            }
            return;
        }

        enemy.Category = category;
        if (enemyNameBoxes.TryGetValue(category, out TextBox? name))
        {
            enemy.Name = string.IsNullOrWhiteSpace(name.Text) ? $"Unnamed {LabelCase(category)}" : name.Text.Trim();
            enemy.Profile["Name"] = enemy.Name;
        }
        if (enemyLevelBoxes.TryGetValue(category, out NumericUpDown? level))
        {
            enemy.Level = (int)level.Value;
        }
        if (enemyMaxHpBoxes.TryGetValue(category, out NumericUpDown? maxHp))
        {
            enemy.MaxHp = (int)maxHp.Value;
        }
        if (enemyCurrentHpBoxes.TryGetValue(category, out NumericUpDown? currentHp))
        {
            enemy.CurrentHp = Math.Min((int)currentHp.Value, enemy.MaxHp);
        }
        if (enemyStatusBoxes.TryGetValue(category, out TextBox? statusBox))
        {
            enemy.Status = statusBox.Text;
        }
        if (enemyNotesBoxes.TryGetValue(category, out TextBox? notes))
        {
            enemy.Notes = notes.Text;
        }
        if (enemyProfileBoxes.TryGetValue(category, out Dictionary<string, TextBox>? profileMap))
        {
            foreach ((string key, TextBox box) in profileMap)
            {
                enemy.Profile[key] = box.Text;
            }
        }
        if (enemyStatBoxes.TryGetValue(category, out Dictionary<string, NumericUpDown>? statMap))
        {
            foreach ((string stat, NumericUpDown box) in statMap)
            {
                enemy.Stats[stat] = (int)box.Value;
            }
        }
        if (enemyAffinityBoxes.TryGetValue(category, out ComboBox? affinity))
        {
            enemy.Affinity = affinity.SelectedItem as string ?? "";
        }
        if (enemyResistanceChecks.TryGetValue(category, out CheckedListBox? resistances))
        {
            enemy.Resistances = CheckedElements(resistances);
        }
        if (enemyWeaknessChecks.TryGetValue(category, out CheckedListBox? weaknesses))
        {
            enemy.Weaknesses = CheckedElements(weaknesses);
        }

        SyncBattleParticipantsFromSources();
        SaveState();
        RefreshBattle();
        RefreshEnemies();
        SelectEnemy(category, enemy.Id);
        RefreshActiveCharacterDisplay();
        if (showStatus)
        {
            SetStatus($"Saved {enemy.Name}.");
        }
    }

    private IEnumerable<EnemyProfile> EnemiesForCategory(string category) => enemies.Where(enemy => EnemyCategory(enemy) == category);

    private static string BookDisplayName(string category) => category switch
    {
        "enemy" => "Monster Book",
        "boss" => "Boss Book",
        "npc" => "NPC Book",
        _ => $"{LabelCase(category)} Book"
    };

    private static string BookKindForCategory(string category) => category switch
    {
        "enemy" => "monster-book",
        "boss" => "boss-book",
        "npc" => "npc-book",
        _ => $"{category}-book"
    };

    private static string BookFileStem(string category) => category switch
    {
        "enemy" => "monster-book",
        "boss" => "boss-book",
        "npc" => "npc-book",
        _ => $"{category}-book"
    };

    private static string CategoryForBookKind(string kind) => kind.ToLowerInvariant() switch
    {
        "monster-book" => "enemy",
        "boss-book" => "boss",
        "npc-book" => "npc",
        _ => ""
    };

    private static bool IsBookKind(string kind) => kind.Equals("campaign-book", StringComparison.OrdinalIgnoreCase)
        || kind.Equals("monster-book", StringComparison.OrdinalIgnoreCase)
        || kind.Equals("boss-book", StringComparison.OrdinalIgnoreCase)
        || kind.Equals("npc-book", StringComparison.OrdinalIgnoreCase);

    private static string BookNameForKind(string kind) => kind.ToLowerInvariant() switch
    {
        "campaign-book" => "Campaign Book",
        "monster-book" => "Monster Book",
        "boss-book" => "Boss Book",
        "npc-book" => "NPC Book",
        _ => "MIRACLES Book"
    };

    private static void RegenerateCharacterIds(CharacterProfile character)
    {
        character.Id = Guid.NewGuid().ToString();
        foreach (EquipmentItem item in character.EquipmentItems)
        {
            item.Id = Guid.NewGuid().ToString();
        }
        foreach (Ability ability in character.SheetAbilities.Concat(character.CombatPassives).Concat(character.CombatActions))
        {
            ability.Id = Guid.NewGuid().ToString();
        }
    }

    private static void RegenerateEnemyIds(EnemyProfile enemy)
    {
        enemy.Id = Guid.NewGuid().ToString();
        foreach (EquipmentItem item in enemy.EquipmentItems)
        {
            item.Id = Guid.NewGuid().ToString();
        }
        foreach (Ability ability in enemy.SheetAbilities.Concat(enemy.CombatPassives).Concat(enemy.CombatActions))
        {
            ability.Id = Guid.NewGuid().ToString();
        }
    }

    private void ExportCurrentCharacter()
    {
        SaveCurrentFromFields();
        ExportMiraclesPackage(new MiraclesFile
        {
            Kind = "character",
            Character = CharacterForExport(current)
        }, $"{SanitizeFileName(current.Name)}.MIRACLES");
    }

    private void ExportSelectedEnemy(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus("Select an enemy first.");
            return;
        }
        ExportMiraclesPackage(new MiraclesFile
        {
            Kind = "enemy",
            Enemy = EnemyForExport(enemy)
        }, $"{SanitizeFileName(enemy.Name)}.MIRACLES");
    }

    private void ExportCampaignBook()
    {
        SaveCurrentFromFields();
        List<CharacterProfile> exported = characters.Select(CharacterForExport).ToList();
        if (exported.Count == 0)
        {
            SetStatus("There are no characters to export.");
            return;
        }

        ExportMiraclesBook(new MiraclesBook
        {
            Kind = "campaign-book",
            Characters = exported
        }, "MIRACLES-campaign-book.MIRACLES", $"Exported Campaign Book with {exported.Count} character sheet(s).");
    }

    private void ExportEnemyBook(string category)
    {
        SaveSelectedEnemyFromFields(category, false);
        List<EnemyProfile> exported = EnemiesForCategory(category).Select(EnemyForExport).ToList();
        if (exported.Count == 0)
        {
            SetStatus($"There are no {LabelCase(category)} sheets to export.");
            return;
        }

        ExportMiraclesBook(new MiraclesBook
        {
            Kind = BookKindForCategory(category),
            Enemies = exported
        }, $"MIRACLES-{BookFileStem(category)}.MIRACLES", $"Exported {BookDisplayName(category)} with {exported.Count} sheet(s).");
    }

    private void ExportMiraclesPackage(MiraclesFile package, string fileName)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "MIRACLES File|*.MIRACLES|JSON File|*.json",
            FileName = fileName
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(package, new JsonSerializerOptions { WriteIndented = true }));
        SetStatus("Exported MIRACLES file.");
    }

    private void ExportMiraclesBook(MiraclesBook book, string fileName, string message)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "MIRACLES Book|*.MIRACLES|JSON File|*.json",
            FileName = fileName
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }
        File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(book, new JsonSerializerOptions { WriteIndented = true }));
        SetStatus(message);
    }

    private void ImportCampaignBook() => ImportMiraclesBookFile(null, "campaign-book");

    private void ImportEnemyBook(string category) => ImportMiraclesBookFile(category, BookKindForCategory(category));

    private void ImportMiraclesBookFile(string? categoryOverride, string expectedKind)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "MIRACLES Book|*.MIRACLES|JSON File|*.json|All Files|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            string raw = File.ReadAllText(dialog.FileName);
            if (!TryImportBookFromRaw(raw, categoryOverride, expectedKind))
            {
                SetStatus($"That file did not contain a {BookNameForKind(expectedKind)}.");
            }
        }
        catch (Exception error)
        {
            SetStatus($"Book import failed: {error.Message}");
        }
    }

    private bool TryImportBookFromRaw(string raw, string? categoryOverride, string? expectedKind)
    {
        MiraclesBook? book = JsonSerializer.Deserialize<MiraclesBook>(raw);
        if (book is null)
        {
            return false;
        }

        string kind = book.Kind ?? "";
        List<CharacterProfile> bookCharacters = book.Characters ?? [];
        List<EnemyProfile> bookEnemies = book.Enemies ?? [];
        bool looksLikeBook = IsBookKind(kind) || bookCharacters.Count > 0 || bookEnemies.Count > 0;
        if (!looksLikeBook)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(expectedKind) && IsBookKind(kind) && !kind.Equals(expectedKind, StringComparison.OrdinalIgnoreCase))
        {
            SetStatus($"That file is a {BookNameForKind(kind)}. Use the matching book import menu.");
            return true;
        }

        if (expectedKind == "campaign-book")
        {
            ImportCharacterBookEntries(bookCharacters);
            return true;
        }

        if (!string.IsNullOrWhiteSpace(categoryOverride))
        {
            ImportEnemyBookEntries(bookEnemies, categoryOverride);
            return true;
        }

        if (bookCharacters.Count > 0 && bookEnemies.Count == 0)
        {
            ImportCharacterBookEntries(bookCharacters);
            return true;
        }

        if (bookEnemies.Count > 0)
        {
            string category = CategoryForBookKind(kind);
            if (string.IsNullOrWhiteSpace(category))
            {
                SetStatus("That enemy-style book needs to be imported from the Enemy, Boss, or NPC book menu.");
                return true;
            }

            ImportEnemyBookEntries(bookEnemies, category);
            return true;
        }

        SetStatus($"That {BookNameForKind(expectedKind ?? kind)} is empty.");
        return true;
    }

    private void ImportCharacterBookEntries(IEnumerable<CharacterProfile> bookCharacters)
    {
        var imported = new List<CharacterProfile>();
        foreach (CharacterProfile? character in bookCharacters)
        {
            if (character is null)
            {
                continue;
            }
            PrepareImportedCharacter(character);
            imported.Add(character);
        }

        if (imported.Count == 0)
        {
            SetStatus("That Campaign Book did not contain any character sheets.");
            return;
        }

        characters.AddRange(imported);
        current = imported[0];
        SaveState();
        RefreshAll();
        SetStatus($"Imported Campaign Book with {imported.Count} character sheet(s).");
    }

    private void ImportEnemyBookEntries(IEnumerable<EnemyProfile> bookEnemies, string category)
    {
        var imported = new List<EnemyProfile>();
        foreach (EnemyProfile? enemy in bookEnemies)
        {
            if (enemy is null)
            {
                continue;
            }
            PrepareImportedEnemy(enemy, category);
            imported.Add(enemy);
        }

        if (imported.Count == 0)
        {
            SetStatus($"That {BookDisplayName(category)} did not contain any {LabelCase(category)} sheets.");
            return;
        }

        enemies.AddRange(imported);
        SaveState();
        RefreshAll();
        SelectEnemy(category, imported[0].Id);
        SetStatus($"Imported {BookDisplayName(category)} with {imported.Count} sheet(s).");
    }

    private static CharacterProfile CharacterForExport(CharacterProfile source)
    {
        CharacterProfile export = source.Clone();
        export.PicturePath = "";
        return export;
    }

    private static EnemyProfile EnemyForExport(EnemyProfile source)
    {
        EnemyProfile export = source.Clone();
        export.PicturePath = "";
        return export;
    }

    private static void PrepareImportedCharacter(CharacterProfile character)
    {
        character.PicturePath = "";
        character.Profile = character.Profile is null
            ? CharacterProfile.ProfileKeys.ToDictionary(key => key, _ => "")
            : new Dictionary<string, string>(character.Profile);
        foreach (string key in CharacterProfile.ProfileKeys)
        {
            character.Profile.TryAdd(key, "");
        }

        character.Stats = character.Stats is null ? MainFormAccessor.EmptyStatMap() : new Dictionary<string, int>(character.Stats);
        character.BaseStats = character.BaseStats is null ? [] : new Dictionary<string, int>(character.BaseStats);
        character.TrainedSkills = character.TrainedSkills is null ? [] : new HashSet<string>(character.TrainedSkills);
        character.SkillBonuses = character.SkillBonuses is null ? MainFormAccessor.EmptySkillMap() : new Dictionary<string, int>(character.SkillBonuses);
        character.SkillDraft = character.SkillDraft is null ? MainFormAccessor.EmptySkillMap() : new Dictionary<string, int>(character.SkillDraft);
        character.SkillHistory = character.SkillHistory is null ? [] : character.SkillHistory.ToList();
        character.EquipmentItems = character.EquipmentItems is null ? [] : character.EquipmentItems.Where(item => item is not null).ToList();
        character.SheetAbilities = character.SheetAbilities is null ? [] : character.SheetAbilities.Where(item => item is not null).ToList();
        character.CombatPassives = character.CombatPassives is null ? [] : character.CombatPassives.Where(item => item is not null).ToList();
        character.CombatActions = character.CombatActions is null ? [] : character.CombatActions.Where(item => item is not null).ToList();
        RegenerateCharacterIds(character);
    }

    private static void PrepareImportedEnemy(EnemyProfile enemy, string category)
    {
        enemy.Category = category;
        enemy.PicturePath = "";
        enemy.Profile = enemy.Profile is null
            ? CharacterProfile.ProfileKeys.ToDictionary(key => key, _ => "")
            : new Dictionary<string, string>(enemy.Profile);
        enemy.Profile.TryAdd("Name", enemy.Name);
        enemy.Stats = enemy.Stats is null ? MainFormAccessor.EmptyStatMap() : new Dictionary<string, int>(enemy.Stats);
        enemy.EquipmentItems = enemy.EquipmentItems is null ? [] : enemy.EquipmentItems.Where(item => item is not null).ToList();
        enemy.SheetAbilities = enemy.SheetAbilities is null ? [] : enemy.SheetAbilities.Where(item => item is not null).ToList();
        enemy.CombatPassives = enemy.CombatPassives is null ? [] : enemy.CombatPassives.Where(item => item is not null).ToList();
        enemy.CombatActions = enemy.CombatActions is null ? [] : enemy.CombatActions.Where(item => item is not null).ToList();
        RegenerateEnemyIds(enemy);
    }

    private void ImportMiraclesFile(string? categoryOverride = null)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "MIRACLES File|*.MIRACLES|JSON File|*.json|All Files|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            string raw = File.ReadAllText(dialog.FileName);
            if (TryImportBookFromRaw(raw, categoryOverride, null))
            {
                return;
            }

            MiraclesFile? package = JsonSerializer.Deserialize<MiraclesFile>(raw);
            HashSet<string> jsonProperties = ReadTopLevelJsonProperties(raw);
            bool rawLooksEnemy = jsonProperties.Contains("Category") || jsonProperties.Contains("MaxHp") || jsonProperties.Contains("CurrentHp");
            bool rawLooksCharacter = jsonProperties.Contains("Type") || jsonProperties.Contains("Profile") || jsonProperties.Contains("Stats") || jsonProperties.Contains("ProgressionMode");
            bool wrappedCharacter = package?.Character is not null;
            bool wrappedEnemy = package?.Enemy is not null;

            if (wrappedCharacter || (categoryOverride is null && rawLooksCharacter && !rawLooksEnemy))
            {
                if (categoryOverride is not null)
                {
                    SetStatus("That file contains a character. Use the Character menu to import it.");
                    return;
                }

                CharacterProfile imported = package?.Character ?? JsonSerializer.Deserialize<CharacterProfile>(raw) ?? CharacterProfile.Blank();
                PrepareImportedCharacter(imported);
                characters.Add(imported);
                current = imported;
                SaveState();
                RefreshAll();
                SetStatus($"Imported character {imported.Name}.");
                return;
            }

            if (wrappedEnemy || rawLooksEnemy)
            {
                EnemyProfile imported = package?.Enemy ?? EnemyProfile.Blank();
                if (package?.Enemy is null)
                {
                    imported = JsonSerializer.Deserialize<EnemyProfile>(raw) ?? EnemyProfile.Blank();
                }
                string importCategory = categoryOverride ?? EnemyCategory(imported);
                PrepareImportedEnemy(imported, importCategory);
                enemies.Add(imported);
                SaveState();
                RefreshAll();
                SelectEnemy(imported.Category, imported.Id);
                SetStatus($"Imported enemy {imported.Name}.");
                return;
            }

            SetStatus("That file did not contain a MIRACLES character or enemy.");
        }
        catch (Exception error)
        {
            SetStatus($"Import failed: {error.Message}");
        }
    }

    private void ImportPastedSheet()
    {
        using var dialog = new PasteImportDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        CharacterProfile imported = ParsePastedCharacter(dialog.PastedText);
        characters.Add(imported);
        current = imported;
        SaveState();
        RefreshAll();
        SetStatus($"Imported pasted character {imported.Name}.");
    }

    private void SaveProgression()
    {
        SaveCurrentFromFields();
        if (current.ProgressionMode != "creation")
        {
            SetStatus("Stats are locked. Use Level Up to reopen one stat point.");
            return;
        }

        CapSkillDraftToBudget("");
        var errors = ValidateCreationMath();
        if (errors.Count > 0)
        {
            SetStatus(string.Join(Environment.NewLine, errors));
            return;
        }

        int creationSkillBudget = CreationSkillBudget();
        if (creationSkillBudget > 0)
        {
            foreach (SkillDef skill in Skills)
            {
                current.SkillBonuses[skill.Key] = current.SkillBonuses.GetValueOrDefault(skill.Key, 0) + current.SkillDraft.GetValueOrDefault(skill.Key, 0);
            }
            current.SkillHistory.Add($"Creation Level {current.Level}: {creationSkillBudget} higher-level skill points assigned.");
            current.SkillDraft = EmptySkillMap();
        }

        current.ProgressionMode = "locked";
        SaveCurrent();
        SetStatus("Character math saved. Stats and trained skills are locked.");
    }

    private void BeginLevelUp()
    {
        SaveCurrentFromFields();
        if (current.ProgressionMode != "locked")
        {
            SetStatus("Save the current character math before starting a level-up.");
            return;
        }
        if (current.Level >= 6)
        {
            SetStatus("This character is already at the highest supported level.");
            return;
        }
        current.PendingLevel = current.Level + 1;
        current.BaseStats = new Dictionary<string, int>(current.Stats);
        current.SkillDraft = EmptySkillMap();
        current.ProgressionMode = "level-up";
        RefreshAll();
        SetStatus("Level-up opened. Add exactly 1 stat point, then spend 15 + Int skill points.");
    }

    private void ResetLevelUpDraft()
    {
        if (current.ProgressionMode != "level-up")
        {
            SetStatus("No level-up changes are open.");
            return;
        }
        current.Stats = new Dictionary<string, int>(current.BaseStats);
        current.SkillDraft = EmptySkillMap();
        RefreshAll();
        SetStatus("Level-up draft reset.");
    }

    private void ConfirmLevelUp()
    {
        SaveCurrentFromFields();
        if (current.ProgressionMode != "level-up")
        {
            SetStatus("Open a level-up before confirming.");
            return;
        }
        var errors = ValidateLevelUpMath();
        if (errors.Count > 0)
        {
            SetStatus(string.Join(Environment.NewLine, errors));
            return;
        }
        if (MessageBox.Show("are you sure? no second chances.", "Confirm Level-Up", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
        {
            ResetLevelUpDraft();
            return;
        }
        current.Level = current.PendingLevel;
        foreach (SkillDef skill in Skills)
        {
            current.SkillBonuses[skill.Key] = current.SkillBonuses.GetValueOrDefault(skill.Key, 0) + current.SkillDraft.GetValueOrDefault(skill.Key, 0);
        }
        current.SkillHistory.Add($"Level {current.Level}: {SkillBudget()} points assigned.");
        current.SkillDraft = EmptySkillMap();
        current.BaseStats.Clear();
        current.PendingLevel = 0;
        current.ProgressionMode = "locked";
        SaveCurrent();
        SetStatus($"Level {current.Level} saved. Stats are locked until the next level up.");
    }

    private void AddSelectedCharacterToBattle()
    {
        if (battleCharacterBox.SelectedIndex < 0 || battleCharacterBox.SelectedIndex >= characters.Count)
        {
            SetStatus("Select a character first.");
            return;
        }
        CharacterProfile character = characters[battleCharacterBox.SelectedIndex];
        battleOrder.Add(BattleParticipant.FromCharacter(character, EffectiveMaxHp(character)));
        RefreshBattle();
        SetStatus($"Added {character.Name} to battle.");
    }

    private void AddSelectedEnemyToBattle()
    {
        if (battleEnemyBox.SelectedIndex < 0 || battleEnemyBox.SelectedIndex >= enemies.Count)
        {
            SetStatus("Select an enemy first.");
            return;
        }
        EnemyProfile enemy = enemies[battleEnemyBox.SelectedIndex];
        battleOrder.Add(BattleParticipant.FromEnemy(enemy, EffectiveMaxHp(enemy)));
        RefreshBattle();
        SetStatus($"Added {enemy.Name} to battle.");
    }

    private void MoveBattleParticipant(int direction)
    {
        int index = battleList.SelectedIndex;
        int nextIndex = index + direction;
        if (index < 0 || nextIndex < 0 || nextIndex >= battleOrder.Count)
        {
            return;
        }
        (battleOrder[index], battleOrder[nextIndex]) = (battleOrder[nextIndex], battleOrder[index]);
        RefreshBattle();
        battleList.SelectedIndex = nextIndex;
    }

    private void NextBattleTurn()
    {
        if (battleOrder.Count <= 1)
        {
            return;
        }
        BattleParticipant active = battleOrder[0];
        battleOrder.RemoveAt(0);
        battleOrder.Add(active);
        RefreshBattle();
        battleList.SelectedIndex = 0;
    }

    private void RemoveBattleParticipant()
    {
        int index = battleList.SelectedIndex;
        if (index < 0 || index >= battleOrder.Count)
        {
            return;
        }
        battleOrder.RemoveAt(index);
        RefreshBattle();
    }

    private void ClearBattle()
    {
        battleOrder.Clear();
        RefreshBattle();
        SetStatus("Battle cleared.");
    }

    private void EditSelectedBattleStats()
    {
        int index = battleList.SelectedIndex;
        if (index < 0 || index >= battleOrder.Count)
        {
            return;
        }
        BattleParticipant participant = battleOrder[index];
        using var dialog = new BattleStatsDialog(participant);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            battleOrder[index] = dialog.Participant;
            RefreshBattle();
        }
    }

    private void UseSelectedBattleAbility()
    {
        if (battleOrder.Count == 0)
        {
            battleResultBox.Text = "No active battle.";
            return;
        }

        BattleParticipant actor = battleOrder[0];
        List<Ability> abilities = ActiveBattleAbilities(actor);
        int abilityIndex = activeAbilityList.SelectedIndex;
        if (abilityIndex < 0 || abilityIndex >= abilities.Count)
        {
            battleResultBox.Text = "Select an active turn ability first.";
            return;
        }

        Ability action = abilities[abilityIndex];
        if (action.Category == "passive")
        {
            battleResultBox.Text = $"{action.Name} is passive and is already factored into battle math.";
            return;
        }

        int targetIndex = battleTargetBox.SelectedIndex;
        if (targetIndex < 0 || targetIndex >= battleOrder.Count)
        {
            battleResultBox.Text = "Select a battle target first.";
            return;
        }

        BattleParticipant target = battleOrder[targetIndex];
        battleResultBox.Text = UseBattleAbility(actor, target, action, Math.Max(0, battleRangeBox.SelectedIndex), (int)battleSituationalBox.Value);
        RefreshBattle();
    }

    private void RefreshBattleDetails()
    {
        activeAbilityList.Items.Clear();
        if (battleOrder.Count == 0)
        {
            activeTurnLabel.Text = "No active battle.";
            RefreshBattleSideDisplays();
            return;
        }

        BattleParticipant active = battleOrder[0];
        activeTurnLabel.Text = $"Active Turn: {active.Name} | HP {active.CurrentHp}/{active.MaxHp} | Status: {EmptyAsNone(active.Status)}";
        foreach (Ability ability in ActiveBattleAbilities(active))
        {
            activeAbilityList.Items.Add($"{LabelCase(ability.Category)}: {ability.Name} | {AbilityDamageLabel(ability)} Dmg | {ability.Element} {ability.TargetType}/{ability.RangeType} | Status: {AbilityStatusSummary(ability)}");
        }
        if (activeAbilityList.Items.Count == 0)
        {
            activeAbilityList.Items.Add("No saved abilities for active participant.");
        }
        else
        {
            activeAbilityList.SelectedIndex = 0;
        }
        RefreshBattleSideDisplays();
    }

    private void RefreshBattleSideDisplays()
    {
        BattleParticipant? actor = battleOrder.Count > 0 ? battleOrder[0] : null;
        BattleParticipant? target = battleTargetBox.SelectedIndex >= 0 && battleTargetBox.SelectedIndex < battleOrder.Count
            ? battleOrder[battleTargetBox.SelectedIndex]
            : null;

        if (BattleTabIsActive())
        {
            PopulateSidebarBattleParticipant(actor);
        }
        PopulateBattleProfile(target, battleTargetPicture, battleTargetName, battleTargetProfile);
    }

    private void PopulateBattleProfile(BattleParticipant? participant, PictureBox picture, Label name, TextBox profile)
    {
        if (participant is null)
        {
            ClearPictureImage(picture);
            name.Text = "No Combatant";
            profile.Text = "";
            return;
        }

        name.Text = participant.Name;
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            if (character is not null)
            {
                SetPictureImage(picture, character.PicturePath);
            }
            else
            {
                ClearPictureImage(picture);
            }
        }
        else
        {
            EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
            if (enemy is not null)
            {
                SetPictureImage(picture, enemy.PicturePath);
            }
            else
            {
                ClearPictureImage(picture);
            }
        }

        profile.Text = BattleProfileText(participant);
    }

    private string BattleProfileText(BattleParticipant participant)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"HP: {participant.CurrentHp}/{participant.MaxHp}");
        builder.AppendLine($"Status: {EmptyAsNone(participant.Status)}");
        builder.AppendLine($"Level: {BattleLevel(participant)}");
        builder.AppendLine($"Stats: {string.Join("  ", StatKeys.Select(stat => $"{stat} {BattleStat(participant, stat)}"))}");

        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            if (character is null)
            {
                return builder.ToString().Trim();
            }

            builder.AppendLine($"Type: {character.Type}");
            AppendProfileSummary(builder, character.Profile, "Name");
            AppendBattleTraits(builder, character.Affinity, character.Resistances, character.Weaknesses);
            builder.AppendLine($"Abilities: {character.CombatActions.Count} active, {character.CombatPassives.Count} passive");
            return builder.ToString().Trim();
        }

        EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
        if (enemy is null)
        {
            return builder.ToString().Trim();
        }

        builder.AppendLine($"Type: {LabelCase(EnemyCategory(enemy))}");
        AppendProfileSummary(builder, enemy.Profile, "Name");
        if (!string.IsNullOrWhiteSpace(enemy.Notes))
        {
            builder.AppendLine($"Notes: {enemy.Notes}");
        }
        AppendBattleTraits(builder, enemy.Affinity, enemy.Resistances, enemy.Weaknesses);
        builder.AppendLine($"Abilities: {enemy.CombatActions.Count} active, {enemy.CombatPassives.Count} passive");
        return builder.ToString().Trim();
    }

    private static void AppendProfileSummary(StringBuilder builder, Dictionary<string, string> profile, params string[] skipKeys)
    {
        var skipped = skipKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach ((string key, string value) in profile)
        {
            if (!skipped.Contains(key) && !string.IsNullOrWhiteSpace(value))
            {
                builder.AppendLine($"{key}: {value}");
            }
        }
    }

    private static void AppendBattleTraits(StringBuilder builder, string affinity, string resistances, string weaknesses)
    {
        if (!string.IsNullOrWhiteSpace(affinity))
        {
            builder.AppendLine($"Affinity: {affinity}");
        }
        if (!string.IsNullOrWhiteSpace(resistances))
        {
            builder.AppendLine($"Resists: {resistances}");
        }
        if (!string.IsNullOrWhiteSpace(weaknesses))
        {
            builder.AppendLine($"Weaknesses: {weaknesses}");
        }
    }

    private List<Ability> ActiveBattleAbilities(BattleParticipant participant)
    {
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            return character is null ? [] : character.CombatPassives.Concat(character.CombatActions).ToList();
        }
        EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
        return enemy is null ? [] : enemy.CombatPassives.Concat(enemy.CombatActions).ToList();
    }

    private string UseBattleAbility(BattleParticipant actor, BattleParticipant target, Ability action, int rangeIndex, int situational)
    {
        int rangeModifier = RangeModifierAt(action.RangeModifiers, rangeIndex);
        if (rangeModifier <= -900)
        {
            return $"{actor.Name} used {action.Name}.{Environment.NewLine}That ability cannot be used at the selected range.";
        }

        SkillDef? skill = Skills.FirstOrDefault(item => item.Key == action.SkillKey);
        int skillValue = skill is null ? 0 : BattleSkillValue(actor, skill);
        int evasion = BattleEvasion(target, action);
        List<Ability> passives = BattlePassives(actor).ToList();
        int passiveHit = passives.Sum(ability => ability.HitModifier);
        int hitFormula = rangeModifier + skillValue - evasion + situational + action.HitModifier + passiveHit;
        int roll = random.Next(1, 101);
        int luck = BattleStat(actor, "Lck");
        string outcome = roll > 95 ? "miss" : roll <= luck ? "crit" : roll <= hitFormula ? "hit" : "miss";

        int rollModifier = outcome == "crit" ? 2 : outcome == "hit" ? 1 : 0;
        int baseDamage = AbilityBaseDamage(action, BattleLevel(actor), passives, token => BattleDamageToken(actor, token), out string baseDamageText);
        double resistance = DamageResistance(target, action.Element, out string resistanceText);
        int damage = (int)Math.Floor(baseDamage * rollModifier * resistance);

        if (damage > 0)
        {
            target.CurrentHp = Math.Max(0, target.CurrentHp - damage);
        }
        string effect = "";
        List<string> statuses = StatusValues(action.StatusKey);
        if (outcome != "miss" && statuses.Count > 0 && (!action.StatusOnCritOnly || outcome == "crit"))
        {
            target.Status = MergeStatusValues(target.Status, statuses);
            effect = $"{Environment.NewLine}Status: {target.Name} is now marked {string.Join(", ", statuses)}.";
        }
        else if (outcome != "miss" && statuses.Count > 0 && action.StatusOnCritOnly)
        {
            effect = $"{Environment.NewLine}Status: {string.Join(", ", statuses)} only applies on a critical hit.";
        }

        return $"{actor.Name} used {action.Name} on {target.Name}.{Environment.NewLine}" +
            $"Hit Formula: range {rangeModifier} + skill {skillValue} - evasion {evasion} + situational {situational} + ability {action.HitModifier} + passive {passiveHit} = {hitFormula}{Environment.NewLine}" +
            $"Roll: 1d100 -> {roll} ({outcome.ToUpperInvariant()}){Environment.NewLine}" +
            $"Damage Formula: {baseDamageText} x roll {rollModifier} x resistance {resistance:0.##} = {damage}{Environment.NewLine}" +
            resistanceText +
            $"{Environment.NewLine}{target.Name} HP: {target.CurrentHp}/{target.MaxHp}{effect}";
    }

    private int BattleEvasion(BattleParticipant target, Ability incomingAction)
    {
        int evasion = BattleStat(target, "Awr") + BattleStat(target, "Ref") + BattlePassiveEvasionBonus(target);
        if (incomingAction.RangeType == "M")
        {
            bool hasMeleeWeapon = BattleEquipment(target).Any(item => item.Equipped && item.SkillKey == "meleeWeapons");
            SkillDef? defenseSkill = Skills.FirstOrDefault(skill => skill.Key == (hasMeleeWeapon ? "meleeWeapons" : "unarmed"));
            if (defenseSkill is not null)
            {
                evasion += BattleSkillValue(target, defenseSkill);
            }
        }
        return evasion;
    }

    private int BattlePassiveEvasionBonus(BattleParticipant participant)
    {
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            return character is null
                ? 0
                : PassiveEvasionBonus(character.SheetAbilities) + PassiveEvasionBonus(character.CombatPassives);
        }

        EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
        return enemy is null
            ? 0
            : PassiveEvasionBonus(enemy.SheetAbilities) + PassiveEvasionBonus(enemy.CombatPassives);
    }

    private double DamageResistance(BattleParticipant target, string element, out string text)
    {
        var notes = new List<string>();
        if (element == "ALM")
        {
            text = "Resistance: ALM ignores resistance.";
            return 1.0;
        }

        double multiplier = 1.0;
        if (BattleAffinity(target).Equals(element, StringComparison.OrdinalIgnoreCase) || HasElement(BattleResistances(target), element))
        {
            multiplier *= 0.5;
            notes.Add("innate resistance x0.5");
        }
        if (BattleEquipment(target).Any(item => item.Equipped && item.ResistanceElement.Equals(element, StringComparison.OrdinalIgnoreCase)))
        {
            multiplier *= 0.75;
            notes.Add("equipment resistance x0.75");
        }
        if (HasElement(BattleWeaknesses(target), element))
        {
            multiplier *= 2.0;
            notes.Add("weakness x2");
        }

        text = notes.Count == 0 ? "Resistance: none" : $"Resistance: {string.Join(", ", notes)}";
        return multiplier;
    }

    private int BattleLevel(BattleParticipant participant)
    {
        if (participant.Kind == "character")
        {
            return characters.FirstOrDefault(character => character.Id == participant.SourceId)?.Level ?? 1;
        }
        return enemies.FirstOrDefault(enemy => enemy.Id == participant.SourceId)?.Level ?? 1;
    }

    private int BattleStat(BattleParticipant participant, string stat)
    {
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            return character is null ? 0 : EffectiveStat(character, stat, true);
        }
        EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
        return enemy is null ? 0 : EffectiveStat(enemy, stat, true);
    }

    private int BattleSkillValue(BattleParticipant participant, SkillDef skill)
    {
        if (participant.Kind == "character")
        {
            CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
            return character is null ? 0 : SkillValue(character, skill, true);
        }
        EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
        return enemy is null ? 0 : SkillValue(enemy, skill, true);
    }

    private IEnumerable<Ability> BattlePassives(BattleParticipant participant)
    {
        if (participant.Kind == "character")
        {
            return characters.FirstOrDefault(item => item.Id == participant.SourceId)?.CombatPassives ?? [];
        }
        return enemies.FirstOrDefault(item => item.Id == participant.SourceId)?.CombatPassives ?? [];
    }

    private IEnumerable<EquipmentItem> BattleEquipment(BattleParticipant participant)
    {
        if (participant.Kind == "character")
        {
            return characters.FirstOrDefault(item => item.Id == participant.SourceId)?.EquipmentItems ?? [];
        }
        return enemies.FirstOrDefault(item => item.Id == participant.SourceId)?.EquipmentItems ?? [];
    }

    private string BattleAffinity(BattleParticipant participant) => participant.Kind == "character"
        ? characters.FirstOrDefault(item => item.Id == participant.SourceId)?.Affinity ?? ""
        : enemies.FirstOrDefault(item => item.Id == participant.SourceId)?.Affinity ?? "";

    private string BattleResistances(BattleParticipant participant) => participant.Kind == "character"
        ? characters.FirstOrDefault(item => item.Id == participant.SourceId)?.Resistances ?? ""
        : enemies.FirstOrDefault(item => item.Id == participant.SourceId)?.Resistances ?? "";

    private string BattleWeaknesses(BattleParticipant participant) => participant.Kind == "character"
        ? characters.FirstOrDefault(item => item.Id == participant.SourceId)?.Weaknesses ?? ""
        : enemies.FirstOrDefault(item => item.Id == participant.SourceId)?.Weaknesses ?? "";

    private void SyncBattleParticipantsFromSources()
    {
        foreach (BattleParticipant participant in battleOrder)
        {
            if (participant.Kind == "character")
            {
                CharacterProfile? character = characters.FirstOrDefault(item => item.Id == participant.SourceId);
                if (character is not null)
                {
                    participant.Name = character.Name;
                    participant.MaxHp = EffectiveMaxHp(character);
                    participant.CurrentHp = Math.Min(participant.CurrentHp, participant.MaxHp);
                }
            }
            else
            {
                EnemyProfile? enemy = enemies.FirstOrDefault(item => item.Id == participant.SourceId);
                if (enemy is not null)
                {
                    participant.Name = enemy.Name;
                    participant.MaxHp = EffectiveMaxHp(enemy);
                    participant.CurrentHp = Math.Min(participant.CurrentHp, participant.MaxHp);
                    participant.Status = enemy.Status;
                }
            }
        }
    }

    private List<string> ValidateCreationMath()
    {
        var errors = new List<string>();
        if (StatTotal() != StatBudget()) errors.Add($"Stat total must be exactly {StatBudget()}.");
        if (current.TrainedSkills.Count != 3) errors.Add("Choose exactly 3 trained skills.");
        int skillBudget = CreationSkillBudget();
        int spent = SkillDraftSpent();
        if (spent != skillBudget) errors.Add($"Spend exactly {skillBudget} higher-level skill points during creation; received {spent}.");
        return errors;
    }

    private List<string> ValidateLevelUpMath()
    {
        var errors = new List<string>();
        int expectedTotal = StatBudgetForLevel(current.PendingLevel);
        if (StatTotal() != expectedTotal) errors.Add($"Level {current.PendingLevel} stat total must be exactly {expectedTotal}.");

        int increase = 0;
        foreach (string stat in StatKeys)
        {
            int baseValue = current.BaseStats.GetValueOrDefault(stat, 0);
            int nextValue = current.Stats.GetValueOrDefault(stat, 0);
            if (nextValue < baseValue) errors.Add($"{stat} cannot decrease during level-up.");
            increase += nextValue - baseValue;
        }
        if (increase != 1) errors.Add("A level-up must add exactly 1 stat point.");

        int spent = current.SkillDraft.Values.Sum();
        if (spent != SkillBudget()) errors.Add($"Spend exactly {SkillBudget()} skill points this level; received {spent}.");
        return errors;
    }

    private void EditSheetAbility(Ability? existing, string type)
    {
        var ability = existing?.Clone() ?? new Ability { Category = type };
        using var dialog = new AbilityDialog(ability, false, type);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Upsert(current.SheetAbilities, dialog.Ability, existing);
            SaveCurrent();
        }
    }

    private void EditCombatPassive(Ability? existing)
    {
        var ability = existing?.Clone() ?? new Ability { Category = "passive", Damage = 0 };
        using var dialog = new AbilityDialog(ability, false, "passive skill");
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Upsert(current.CombatPassives, dialog.Ability, existing);
            SaveCurrent();
        }
    }

    private void EditCombatAction(Ability? existing, string category)
    {
        var ability = existing?.Clone() ?? new Ability { Category = category, RangeModifiers = DefaultRangeModifiers(category) };
        using var dialog = new AbilityDialog(ability, true, category);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Upsert(current.CombatActions, dialog.Ability, existing);
            SaveCurrent();
        }
    }

    private void EditEquipmentItem(EquipmentItem? existing)
    {
        var item = existing?.Clone() ?? new EquipmentItem();
        using var dialog = new EquipmentDialog(item);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            UpsertEquipment(current.EquipmentItems, dialog.Item, existing);
            SaveCurrent();
        }
    }

    private void EditSelectedEquipment()
    {
        if (equipmentList.SelectedIndex < 0 || equipmentList.SelectedIndex >= current.EquipmentItems.Count)
        {
            return;
        }
        EditEquipmentItem(current.EquipmentItems[equipmentList.SelectedIndex]);
    }

    private void DeleteSelectedEquipment()
    {
        if (equipmentList.SelectedIndex < 0 || equipmentList.SelectedIndex >= current.EquipmentItems.Count)
        {
            return;
        }
        current.EquipmentItems.RemoveAt(equipmentList.SelectedIndex);
        SaveCurrent();
    }

    private void EditSelectedAbility(ListBox list, List<Ability> abilities, bool sheetAbility)
    {
        if (list.SelectedIndex < 0 || list.SelectedIndex >= abilities.Count) return;
        Ability selected = abilities[list.SelectedIndex];
        if (sheetAbility) EditSheetAbility(selected, selected.Category);
        else EditCombatPassive(selected);
    }

    private void EditSelectedCombatAction()
    {
        if (combatActionList.SelectedIndex < 0 || combatActionList.SelectedIndex >= current.CombatActions.Count) return;
        Ability selected = current.CombatActions[combatActionList.SelectedIndex];
        EditCombatAction(selected, selected.Category);
    }

    private void DeleteSelectedAbility(ListBox list, List<Ability> abilities)
    {
        if (list.SelectedIndex < 0 || list.SelectedIndex >= abilities.Count) return;
        abilities.RemoveAt(list.SelectedIndex);
        SaveCurrent();
    }

    private void EditEnemySheetAbility(string category, Ability? existing, string type)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        var ability = existing?.Clone() ?? new Ability { Category = type };
        using var dialog = new AbilityDialog(ability, false, type);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            dialog.Ability.Category = type;
            Upsert(enemy.SheetAbilities, dialog.Ability, existing);
            SaveEnemyAbilityChange(category, enemy.Id, "Saved NPC ability.");
        }
    }

    private void EditEnemyEquipmentItem(string category, EquipmentItem? existing)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        var item = existing?.Clone() ?? new EquipmentItem();
        using var dialog = new EquipmentDialog(item);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            UpsertEquipment(enemy.EquipmentItems, dialog.Item, existing);
            SaveEnemyAbilityChange(category, enemy.Id, "Saved equipment.");
        }
    }

    private void EditSelectedEnemyEquipment(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || !enemyEquipmentLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }
        if (list.SelectedIndex < 0 || list.SelectedIndex >= enemy.EquipmentItems.Count)
        {
            return;
        }
        EditEnemyEquipmentItem(category, enemy.EquipmentItems[list.SelectedIndex]);
    }

    private void DeleteSelectedEnemyEquipment(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || !enemyEquipmentLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }
        if (list.SelectedIndex < 0 || list.SelectedIndex >= enemy.EquipmentItems.Count)
        {
            return;
        }
        enemy.EquipmentItems.RemoveAt(list.SelectedIndex);
        SaveEnemyAbilityChange(category, enemy.Id, "Deleted equipment.");
    }

    private void EditSelectedEnemySheetAbility(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || !enemySheetAbilityLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }
        if (list.SelectedIndex < 0 || list.SelectedIndex >= enemy.SheetAbilities.Count)
        {
            return;
        }
        Ability selected = enemy.SheetAbilities[list.SelectedIndex];
        EditEnemySheetAbility(category, selected, selected.Category);
    }

    private void EditEnemyCombatPassive(string category, Ability? existing)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        var ability = existing?.Clone() ?? new Ability { Category = "passive", Damage = 0 };
        using var dialog = new AbilityDialog(ability, false, "passive skill");
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            dialog.Ability.Category = "passive";
            Upsert(enemy.CombatPassives, dialog.Ability, existing);
            SaveEnemyAbilityChange(category, enemy.Id, "Saved passive skill.");
        }
    }

    private void EditSelectedEnemyCombatPassive(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || !enemyPassiveLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }
        if (list.SelectedIndex < 0 || list.SelectedIndex >= enemy.CombatPassives.Count)
        {
            return;
        }
        EditEnemyCombatPassive(category, enemy.CombatPassives[list.SelectedIndex]);
    }

    private void EditEnemyCombatAction(string category, Ability? existing, string actionCategory)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null)
        {
            SetStatus($"Select a {LabelCase(category)} sheet first.");
            return;
        }

        var ability = existing?.Clone() ?? new Ability { Category = actionCategory, RangeModifiers = DefaultRangeModifiers(actionCategory) };
        using var dialog = new AbilityDialog(ability, true, actionCategory);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            dialog.Ability.Category = actionCategory;
            Upsert(enemy.CombatActions, dialog.Ability, existing);
            SaveEnemyAbilityChange(category, enemy.Id, "Saved combat ability.");
        }
    }

    private void EditSelectedEnemyCombatAction(string category)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || !enemyCombatActionLists.TryGetValue(category, out ListBox? list))
        {
            return;
        }
        if (list.SelectedIndex < 0 || list.SelectedIndex >= enemy.CombatActions.Count)
        {
            return;
        }
        Ability selected = enemy.CombatActions[list.SelectedIndex];
        EditEnemyCombatAction(category, selected, selected.Category);
    }

    private void DeleteSelectedEnemyAbility(string category, ListBox list, List<Ability>? abilities)
    {
        EnemyProfile? enemy = SelectedEnemy(category);
        if (enemy is null || abilities is null || list.SelectedIndex < 0 || list.SelectedIndex >= abilities.Count)
        {
            return;
        }

        abilities.RemoveAt(list.SelectedIndex);
        SaveEnemyAbilityChange(category, enemy.Id, "Deleted ability.");
    }

    private void SaveEnemyAbilityChange(string category, string enemyId, string message)
    {
        SyncBattleParticipantsFromSources();
        SaveState();
        RefreshEnemies();
        RefreshBattle();
        SelectEnemy(category, enemyId);
        SetStatus(message);
    }

    private static void Upsert(List<Ability> abilities, Ability draft, Ability? existing)
    {
        if (existing is not null)
        {
            int index = abilities.IndexOf(existing);
            if (index >= 0)
            {
                draft.Id = existing.Id;
                abilities[index] = draft;
                return;
            }
        }
        abilities.Add(draft);
    }

    private static void UpsertEquipment(List<EquipmentItem> equipment, EquipmentItem draft, EquipmentItem? existing)
    {
        if (existing is not null)
        {
            int index = equipment.IndexOf(existing);
            if (index >= 0)
            {
                draft.Id = existing.Id;
                equipment[index] = draft;
                return;
            }
        }
        equipment.Add(draft);
    }

    private static string EquipmentLabel(EquipmentItem item)
    {
        var parts = new List<string>();
        if (item.StatBonus != 0 && !string.IsNullOrWhiteSpace(item.StatKey)) parts.Add($"{item.StatKey} {item.StatBonus:+#;-#;0}");
        if (item.SkillBonus != 0 && !string.IsNullOrWhiteSpace(item.SkillKey)) parts.Add($"{SkillLabel(item.SkillKey)} {item.SkillBonus:+#;-#;0}");
        if (!string.IsNullOrWhiteSpace(item.ResistanceElement)) parts.Add($"{item.ResistanceElement} resist");
        string modifiers = parts.Count == 0 ? "no modifiers" : string.Join(", ", parts);
        return $"{(item.Equipped ? "[Equipped]" : "[Stored]")} {item.Name} - {modifiers}";
    }

    private static string AbilityModifierSummary(Ability ability)
    {
        var parts = new List<string>();
        if (ability.StatModifier != 0 && !string.IsNullOrWhiteSpace(ability.StatModifierKey)) parts.Add($"{ability.StatModifierKey} {ability.StatModifier:+#;-#;0}");
        if (ability.SkillModifier != 0 && !string.IsNullOrWhiteSpace(ability.SkillModifierKey)) parts.Add($"{SkillLabel(ability.SkillModifierKey)} {ability.SkillModifier:+#;-#;0}");
        if (ability.MaxHpModifier != 0) parts.Add($"Max HP {ability.MaxHpModifier:+#;-#;0}");
        if (ability.EvasionModifier != 0) parts.Add($"Evasion {ability.EvasionModifier:+#;-#;0}");
        return parts.Count == 0 ? "no modifiers" : string.Join(", ", parts);
    }

    private static string AbilityDamageLabel(Ability ability) => string.IsNullOrWhiteSpace(ability.DamageFormula)
        ? ability.Damage.ToString()
        : ability.DamageFormula.Trim();

    private static string AbilityStatusSummary(Ability ability)
    {
        List<string> statuses = StatusValues(ability.StatusKey);
        if (statuses.Count == 0)
        {
            return "none";
        }

        string critOnly = ability.StatusOnCritOnly ? " (crit only)" : "";
        return $"{string.Join(", ", statuses)}{critOnly}";
    }

    private static List<string> StatusValues(string saved)
    {
        if (string.IsNullOrWhiteSpace(saved))
        {
            return [];
        }

        return saved.Split([',', '/', ';', '|'], StringSplitOptions.RemoveEmptyEntries)
            .Select(status => status.Trim())
            .Where(status => status.Length > 0 && !status.Equals("none", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string MergeStatusValues(string existing, IEnumerable<string> additions)
    {
        List<string> merged = StatusValues(existing);
        foreach (string status in additions.Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            if (!merged.Contains(status, StringComparer.OrdinalIgnoreCase))
            {
                merged.Add(status);
            }
        }

        return string.Join(", ", merged);
    }

    private static string SkillLabel(string key) => Skills.FirstOrDefault(skill => skill.Key == key)?.Label ?? key;

    private static CheckedListBox ElementChecklist()
    {
        var list = new CheckedListBox
        {
            Width = 300,
            Height = 110,
            CheckOnClick = true
        };
        list.Items.AddRange(CombatElements);
        return list;
    }

    private static string CheckedElements(CheckedListBox list) => string.Join(", ", list.CheckedItems.Cast<object>().Select(item => item.ToString()).Where(item => !string.IsNullOrWhiteSpace(item)));

    private static void SetCheckedElements(CheckedListBox list, string saved)
    {
        HashSet<string> selected = saved.Split([',', '/', ';', ' '], StringSplitOptions.RemoveEmptyEntries).Select(item => item.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < list.Items.Count; index += 1)
        {
            string value = list.Items[index]?.ToString() ?? "";
            list.SetItemChecked(index, selected.Contains(value));
        }
    }

    private CharacterProfile ParsePastedCharacter(string text)
    {
        text = NormalizeSheetText(text);
        string adventureBlock = ReadSection(text, "ADVENTURE ABILITIES", "COMBAT ABILITIES", "INVENTORY", "ACTIVE QUESTS", "COMPLETED QUESTS");
        string combatBlock = ReadSection(text, "COMBAT ABILITIES", "INVENTORY", "ACTIVE QUESTS", "COMPLETED QUESTS");
        string adventureSource = string.IsNullOrWhiteSpace(adventureBlock) ? text : adventureBlock;
        string combatSource = string.IsNullOrWhiteSpace(combatBlock) ? text : combatBlock;

        var character = CharacterProfile.Blank();
        character.Type = text.Contains("COMBAT ABILITIES", StringComparison.OrdinalIgnoreCase)
            ? "Full RPG"
            : text.Contains("ADVENTURE ABILITIES", StringComparison.OrdinalIgnoreCase) ? "Adventurer RP" : "RP";

        foreach (string key in CharacterProfile.ProfileKeys)
        {
            string value = ReadLabeledValue(adventureSource, key);
            if (string.IsNullOrWhiteSpace(value) && key == "Name")
            {
                value = ReadLabeledValue(combatSource, "Name");
            }
            if (!string.IsNullOrWhiteSpace(value))
            {
                character.Profile[key] = value;
            }
        }

        int parsedLevel = ParseInt(ReadLabeledValue(combatSource, "Level"), 1);
        character.Level = Math.Max(1, Math.Min(6, parsedLevel));
        string statsBlock = ReadSection(adventureSource, "Stats", "Skills", "Active Abilities:", "Passive Abilities:", "---------------------------------------");
        foreach (string stat in StatKeys)
        {
            string value = ReadLabeledValue(string.IsNullOrWhiteSpace(statsBlock) ? adventureSource : statsBlock, stat);
            character.Stats[stat] = value.Equals("X", StringComparison.OrdinalIgnoreCase) ? 0 : Math.Max(0, Math.Min(10, ParseInt(value, 0)));
        }

        ImportPastedSkillTotals(character, ReadSection(adventureSource, "Skills", "Active Abilities:", "Passive Abilities:", "---------------------------------------"));

        character.Affinity = ReadLabeledValue(combatSource, "Elemental Affinity");
        character.Resistances = ReadLabeledValue(combatSource, "Resistances");
        character.Weaknesses = ReadLabeledValue(combatSource, "Weaknesses");
        character.Equipment = ReadBlock(combatSource, "Equipment:", "Passive Skills:");
        character.EquipmentItems.AddRange(ParseEquipmentBlock(character.Equipment));
        character.SheetAbilities.AddRange(ParseAbilityBlock(adventureSource, "Active Abilities:", "Passive Abilities:", "active"));
        character.SheetAbilities.AddRange(ParseAbilityBlock(adventureSource, "Passive Abilities:", "---------------------------------------", "passive"));
        character.CombatPassives.AddRange(ParsePassiveSkillBlock(combatSource));
        character.CombatActions.AddRange(ParseAttackBlock(combatSource, "Regular Attacks:", "Special Attacks:", "regular"));
        character.CombatActions.AddRange(ParseAttackBlock(combatSource, "Special Attacks:", "Signature Attack:", "special"));
        character.CombatActions.AddRange(ParseAttackBlock(combatSource, "Signature Attack:", "---------------------------------------", "signature"));

        if (StatTotal(character.Stats) == StatBudgetForLevel(character.Level))
        {
            character.ProgressionMode = "locked";
        }
        return character;
    }

    private static string NormalizeSheetText(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Trim().Trim('{', '}', '[', ']', ' ', '\n', '\t');

    private static string ReadSection(string text, string start, params string[] ends)
    {
        int startIndex = text.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0) return "";
        startIndex += start.Length;

        int endIndex = text.Length;
        foreach (string end in ends)
        {
            int candidate = text.IndexOf(end, startIndex, StringComparison.OrdinalIgnoreCase);
            if (candidate >= 0 && candidate < endIndex)
            {
                endIndex = candidate;
            }
        }
        return text[startIndex..endIndex].Trim();
    }

    private static void ImportPastedSkillTotals(CharacterProfile character, string skillsBlock)
    {
        if (string.IsNullOrWhiteSpace(skillsBlock))
        {
            return;
        }

        foreach (SkillDef skill in Skills)
        {
            string value = ReadLabeledValue(skillsBlock, $"({skill.Prefix}) {skill.Label}");
            if (string.IsNullOrWhiteSpace(value))
            {
                value = ReadLabeledValue(skillsBlock, skill.Label);
            }
            if (string.IsNullOrWhiteSpace(value) || value.Equals("X", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            bool trained = value.Contains("(+)", StringComparison.OrdinalIgnoreCase) || value.Contains('+');
            if (trained)
            {
                character.TrainedSkills.Add(skill.Key);
            }

            int pastedTotal = Math.Max(0, ParseInt(value, 0));
            int baseTotal = BaseSkillValue(character, skill) + (trained ? 15 : 0);
            character.SkillBonuses[skill.Key] = Math.Max(0, pastedTotal - baseTotal);
        }
    }

    private static int BaseSkillValue(CharacterProfile character, SkillDef skill)
    {
        int linkedStat = character.Stats.GetValueOrDefault(skill.Stat, 0);
        int luck = character.Stats.GetValueOrDefault("Lck", 0);
        return 2 + ((luck + 1) / 2) + (2 * linkedStat);
    }

    private static string ReadLabeledValue(string text, string label)
    {
        foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            string trimmed = line.Trim();
            int colon = trimmed.IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            string foundLabel = trimmed[..colon].Trim();
            if (foundLabel.Equals(label, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[(colon + 1)..].Trim();
            }
        }
        return "";
    }

    private static string ReadBlock(string text, string start, string end)
    {
        text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        int startIndex = text.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0) return "";
        startIndex += start.Length;
        int endIndex = text.IndexOf(end, startIndex, StringComparison.OrdinalIgnoreCase);
        if (endIndex < 0) endIndex = text.Length;
        return text[startIndex..endIndex].Trim();
    }

    private List<Ability> ParseAbilityBlock(string text, string start, string end, string category)
    {
        string block = ReadBlock(text, start, end);
        var abilities = new List<Ability>();
        foreach (string line in block.Replace("\r", "").Split('\n').Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            string clean = TrimBullet(line);
            if (clean.StartsWith("Title:", StringComparison.OrdinalIgnoreCase)) continue;
            string[] parts = clean.Split(':', 2);
            abilities.Add(new Ability
            {
                Category = category,
                Name = string.IsNullOrWhiteSpace(parts[0]) ? "Unnamed Ability" : parts[0].Trim(),
                Description = parts.Length > 1 ? parts[1].Trim() : ""
            });
        }
        return abilities;
    }

    private List<Ability> ParsePassiveSkillBlock(string text)
    {
        string block = ReadBlock(text, "Passive Skills:", "Regular Attacks:");
        var passives = new List<Ability>();
        foreach (string line in block.Replace("\r", "").Split('\n').Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            string clean = TrimBullet(line);
            if (clean.StartsWith("<NAME>", StringComparison.OrdinalIgnoreCase)) continue;
            string[] parts = clean.Split(':', 2);
            passives.Add(new Ability
            {
                Category = "passive",
                Name = string.IsNullOrWhiteSpace(parts[0]) ? "Passive Skill" : parts[0].Trim(),
                Description = parts.Length > 1 ? parts[1].Trim() : ""
            });
        }
        return passives;
    }

    private static List<EquipmentItem> ParseEquipmentBlock(string block)
    {
        var equipment = new List<EquipmentItem>();
        foreach (string line in block.Replace("\r", "").Split('\n').Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            string clean = TrimBullet(line);
            if (clean.StartsWith("<NAME>", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string[] parts = clean.Split(':', 2);
            equipment.Add(new EquipmentItem
            {
                Name = string.IsNullOrWhiteSpace(parts[0]) ? "Imported Equipment" : parts[0].Trim(),
                Effect = parts.Length > 1 ? parts[1].Trim() : "",
                Equipped = true
            });
        }
        return equipment;
    }

    private List<Ability> ParseAttackBlock(string text, string start, string end, string category)
    {
        string block = ReadBlock(text, start, end);
        var actions = new List<Ability>();
        foreach (string line in block.Replace("\r", "").Split('\n').Select(item => item.Trim()).Where(item => item.Length > 0))
        {
            string clean = TrimNumbered(TrimBullet(line));
            if (clean.StartsWith("<NAME>", StringComparison.OrdinalIgnoreCase)) continue;
            string[] nameSplit = clean.Split(':', 2);
            string name = nameSplit[0].Trim();
            string rest = nameSplit.Length > 1 ? nameSplit[1].Trim() : "";
            string damageToken = ParseDamageToken(rest);
            int damage = ParseFixedDamage(damageToken);
            string damageFormula = ParseDamageFormula(damageToken);
            string element = "PHY";
            string target = "I";
            string range = "R";
            string rangeModifiers = DefaultRangeModifiers(category);
            int open = rest.IndexOf('(');
            int close = rest.IndexOf(')');
            if (open >= 0 && close > open)
            {
                string[] codes = rest[(open + 1)..close].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (codes.Length > 0) element = codes[0];
                if (codes.Length > 1 && codes[1].Contains('/'))
                {
                    string[] targetRange = codes[1].Split('/');
                    target = targetRange.ElementAtOrDefault(0) ?? target;
                    range = targetRange.ElementAtOrDefault(1) ?? range;
                }
                if (codes.Length > 2)
                {
                    rangeModifiers = codes[2];
                }
            }

            string description = close >= 0 && close + 1 < rest.Length ? rest[(close + 1)..].Trim().TrimStart(':').Trim() : "";
            List<string> importedStatuses = ParseStatusesFromDescription(description);
            actions.Add(new Ability
            {
                Category = category,
                Name = string.IsNullOrWhiteSpace(name) ? "Unnamed Attack" : name,
                Damage = damage,
                DamageFormula = damageFormula,
                Element = element,
                TargetType = target,
                RangeType = range,
                RangeModifiers = rangeModifiers,
                StatusKey = importedStatuses.Count == 0 ? "none" : string.Join(", ", importedStatuses),
                StatusOnCritOnly = importedStatuses.Count > 0 && StatusCritOnlyFromDescription(description),
                Description = description
            });
        }
        return actions;
    }

    private static string TrimBullet(string line) => line.TrimStart('\u2022', '\uFEFF', '-', '~', ' ', '\t').Trim();

    private static string TrimNumbered(string line)
    {
        int close = line.IndexOf(')');
        if (close > 0 && line[..close].All(char.IsDigit))
        {
            return line[(close + 1)..].Trim();
        }
        return line;
    }

    private static int ParseDamage(string text)
    {
        return ParseFixedDamage(ParseDamageToken(text));
    }

    private static List<string> ParseStatusesFromDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return [];
        }

        return StatusKeys
            .Where(status => Regex.IsMatch(description, $@"\b{Regex.Escape(status)}\b", RegexOptions.IgnoreCase))
            .ToList();
    }

    private static bool StatusCritOnlyFromDescription(string description)
    {
        return Regex.IsMatch(description, @"\b(on|upon)\s+(a\s+)?crit(ical)?\b|\bcrit(ical)?\s+hit\b", RegexOptions.IgnoreCase);
    }

    private static string ParseDamageToken(string text)
    {
        int damageMarker = text.IndexOf("Dmg", StringComparison.OrdinalIgnoreCase);
        string damageSource = damageMarker >= 0 ? text[..damageMarker] : text;
        return damageSource.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
    }

    private static int ParseFixedDamage(string token)
    {
        return int.TryParse(token.Trim(), out int damage) ? damage : 0;
    }

    private static string ParseDamageFormula(string token)
    {
        string trimmed = token.Trim();
        return string.IsNullOrWhiteSpace(trimmed) || int.TryParse(trimmed, out _) ? "" : trimmed;
    }

    private static int ParseInt(string text, int fallback)
    {
        string trimmed = text.Trim();
        if (int.TryParse(trimmed, out int direct))
        {
            return direct;
        }

        for (int index = 0; index < trimmed.Length; index += 1)
        {
            bool startsNumber = char.IsDigit(trimmed[index]) || (trimmed[index] == '-' && index + 1 < trimmed.Length && char.IsDigit(trimmed[index + 1]));
            if (!startsNumber)
            {
                continue;
            }

            int end = index + (trimmed[index] == '-' ? 1 : 0);
            while (end < trimmed.Length && char.IsDigit(trimmed[end]))
            {
                end += 1;
            }
            return int.TryParse(trimmed[index..end], out int parsed) ? parsed : fallback;
        }
        return fallback;
    }

    private static int StatTotal(Dictionary<string, int> stats) => StatKeys.Sum(stat => stats.GetValueOrDefault(stat, 0));

    private string RollCheck(string label, int value, int target, int modifier, string advantage)
    {
        bool skillCheck = label.StartsWith("Skill:", StringComparison.OrdinalIgnoreCase);
        int dieSize = skillCheck ? 100 : 20;
        int first = random.Next(1, dieSize + 1);
        int kept = first;
        string rollText = first.ToString();
        if (advantage != "Normal")
        {
            int second = random.Next(1, dieSize + 1);
            kept = skillCheck
                ? advantage == "Advantage" ? Math.Min(first, second) : Math.Max(first, second)
                : advantage == "Advantage" ? Math.Max(first, second) : Math.Min(first, second);
            rollText = $"{first}, {second} -> kept {kept}";
        }

        if (skillCheck)
        {
            int threshold = Math.Max(0, Math.Min(100, value + modifier + target));
            bool success = kept <= threshold && kept <= 95;
            return $"{label}{Environment.NewLine}Skill Value: {value}{Environment.NewLine}Difficulty: {target}{Environment.NewLine}Modifier: {modifier}{Environment.NewLine}Roll: 1d100 -> {rollText}{Environment.NewLine}Success Threshold: {value} + {modifier} + {target} = {threshold}{Environment.NewLine}Result: {(success ? "SUCCESS" : "FAILURE")}";
        }

        int total = kept + value + modifier;
        return $"{label}{Environment.NewLine}Stat Value: {value}{Environment.NewLine}Target: {target}{Environment.NewLine}Roll: 1d20 -> {rollText}{Environment.NewLine}Total: {kept} + {value} + {modifier} = {total}{Environment.NewLine}Result: {(total >= target ? "SUCCESS" : "FAILURE")}";
    }

    private string UseCombatAbility(Ability action, int targetEvasion, int situational)
    {
        SkillDef? skill = Skills.FirstOrDefault(item => item.Key == action.SkillKey);
        int skillValue = skill is null ? 0 : SkillValue(skill);
        int rangeModifier = FirstRangeModifier(action.RangeModifiers);
        List<Ability> passives = current.CombatPassives.ToList();
        int passiveHit = passives.Sum(ability => ability.HitModifier);
        int hitFormula = rangeModifier + skillValue - targetEvasion + situational + action.HitModifier + passiveHit;
        int roll = random.Next(1, 101);
        string outcome = roll > 95 ? "miss" : roll <= EffectiveStat(current, "Lck", false) ? "crit" : roll <= hitFormula ? "hit" : "miss";
        int baseDamage = AbilityBaseDamage(action, current.Level, passives, CurrentCharacterDamageToken, out string baseDamageText);
        int damage = outcome == "miss" ? 0 : baseDamage * (outcome == "crit" ? 2 : 1);
        List<string> statuses = StatusValues(action.StatusKey);
        string effect = statuses.Count == 0
            ? ""
            : action.StatusOnCritOnly
                ? $"{Environment.NewLine}Effect: {string.Join(", ", statuses)} applies on crit only."
                : $"{Environment.NewLine}Effect: {string.Join(", ", statuses)} may apply on a hit.";
        return $"{current.Name} used {action.Name}.{Environment.NewLine}Hit Formula: range {rangeModifier} + skill {skillValue} - evasion {targetEvasion} + situational {situational} + ability {action.HitModifier} + passive {passiveHit} = {hitFormula}{Environment.NewLine}Roll: 1d100 -> {roll}{Environment.NewLine}Result: {outcome.ToUpperInvariant()}{Environment.NewLine}Damage Formula: {baseDamageText}{Environment.NewLine}Damage: {damage}{effect}";
    }

    private int ReadCheckValue(int position)
    {
        if (position < StatKeys.Length) return EffectiveStat(current, StatKeys[position], false);
        return SkillValue(Skills[position - StatKeys.Length]);
    }

    private int SkillValue(SkillDef skill) => SkillValue(current, skill, false);

    private int SkillValue(CharacterProfile character, SkillDef skill, bool includeCombatPassives)
    {
        int linkedStat = EffectiveStat(character, skill.Stat, includeCombatPassives);
        int luck = EffectiveStat(character, "Lck", includeCombatPassives);
        int trained = character.TrainedSkills.Contains(skill.Key) ? 15 : 0;
        int bonus = character.SkillBonuses.GetValueOrDefault(skill.Key, 0);
        int draft = character.ProgressionMode is "creation" or "level-up" ? character.SkillDraft.GetValueOrDefault(skill.Key, 0) : 0;
        int equipment = character.EquipmentItems.Where(item => item.Equipped && item.SkillKey == skill.Key).Sum(item => item.SkillBonus);
        int sheetPassive = character.SheetAbilities.Where(IsPassiveAbility).Where(ability => ability.SkillModifierKey == skill.Key).Sum(ability => ability.SkillModifier);
        int passive = includeCombatPassives ? character.CombatPassives.Where(ability => ability.SkillModifierKey == skill.Key).Sum(ability => ability.SkillModifier) : 0;
        return 2 + ((luck + 1) / 2) + (2 * linkedStat) + trained + bonus + draft + equipment + sheetPassive + passive;
    }

    private int SkillValue(EnemyProfile enemy, SkillDef skill, bool includeCombatPassives)
    {
        int linkedStat = EffectiveStat(enemy, skill.Stat, includeCombatPassives);
        int luck = EffectiveStat(enemy, "Lck", includeCombatPassives);
        int equipment = enemy.EquipmentItems.Where(item => item.Equipped && item.SkillKey == skill.Key).Sum(item => item.SkillBonus);
        int sheetPassive = enemy.SheetAbilities.Where(IsPassiveAbility).Where(ability => ability.SkillModifierKey == skill.Key).Sum(ability => ability.SkillModifier);
        int passive = includeCombatPassives ? enemy.CombatPassives.Where(ability => ability.SkillModifierKey == skill.Key).Sum(ability => ability.SkillModifier) : 0;
        return 2 + ((luck + 1) / 2) + (2 * linkedStat) + equipment + sheetPassive + passive;
    }

    private static int EffectiveStat(CharacterProfile character, string stat, bool includeCombatPassives)
    {
        int equipment = character.EquipmentItems.Where(item => item.Equipped && item.StatKey == stat).Sum(item => item.StatBonus);
        int sheetPassive = character.SheetAbilities.Where(IsPassiveAbility).Where(ability => ability.StatModifierKey == stat).Sum(ability => ability.StatModifier);
        int passive = includeCombatPassives ? character.CombatPassives.Where(ability => ability.StatModifierKey == stat).Sum(ability => ability.StatModifier) : 0;
        return Math.Max(0, character.Stats.GetValueOrDefault(stat, 0) + equipment + sheetPassive + passive);
    }

    private static int EffectiveStat(EnemyProfile enemy, string stat, bool includeCombatPassives)
    {
        int equipment = enemy.EquipmentItems.Where(item => item.Equipped && item.StatKey == stat).Sum(item => item.StatBonus);
        int sheetPassive = enemy.SheetAbilities.Where(IsPassiveAbility).Where(ability => ability.StatModifierKey == stat).Sum(ability => ability.StatModifier);
        int passive = includeCombatPassives ? enemy.CombatPassives.Where(ability => ability.StatModifierKey == stat).Sum(ability => ability.StatModifier) : 0;
        return Math.Max(0, enemy.Stats.GetValueOrDefault(stat, 0) + equipment + sheetPassive + passive);
    }

    private string BuildSheetText()
    {
        var sheet = new StringBuilder();
        sheet.AppendLine(current.Type == "RP" ? "CHARACTER DESCRIPTION" : "ADVENTURE ABILITIES");
        foreach (string key in CharacterProfile.ProfileKeys) sheet.AppendLine($"{key}: {current.Profile.GetValueOrDefault(key, "")}");

        if (current.Type != "RP")
        {
            sheet.AppendLine().AppendLine("Stats").AppendLine($"Level: {current.Level}");
            foreach (string stat in StatKeys) sheet.AppendLine($"{stat}: {current.Stats.GetValueOrDefault(stat, 0)}");

            sheet.AppendLine().AppendLine("Skills");
            foreach (SkillDef skill in Skills)
            {
                sheet.AppendLine($"({skill.Prefix}) {skill.Label}: {SkillValue(skill)}{(current.TrainedSkills.Contains(skill.Key) ? " (+)" : "")}");
            }

            sheet.AppendLine().AppendLine("Active Abilities:");
            AppendAbilityLines(sheet, current.SheetAbilities, "active", "- Title: Description");
            sheet.AppendLine().AppendLine("Passive Abilities:");
            AppendAbilityLines(sheet, current.SheetAbilities, "passive", "- Title: Description");
        }

        if (current.Type == "Full RPG")
        {
            sheet.AppendLine("---------------------------------------").AppendLine("COMBAT ABILITIES");
            sheet.AppendLine($"Level: {current.Level}");
            sheet.AppendLine($"Max HP: {EffectiveMaxHp(current)}");
            sheet.AppendLine($"Elemental Affinity: {current.Affinity}");
            sheet.AppendLine($"Resistances: {current.Resistances}");
            sheet.AppendLine($"Weaknesses: {current.Weaknesses}");
            sheet.AppendLine().AppendLine("Equipment:");
            if (current.EquipmentItems.Count == 0)
            {
                sheet.AppendLine(string.IsNullOrWhiteSpace(current.Equipment) ? "- <NAME>: <EFFECT>" : current.Equipment);
            }
            else
            {
                foreach (EquipmentItem item in current.EquipmentItems)
                {
                    sheet.AppendLine($"- {item.Name}: {item.Effect} {EquipmentLabel(item)}");
                }
            }
            sheet.AppendLine().AppendLine("Passive Skills:");
            if (current.CombatPassives.Count == 0) sheet.AppendLine("- <NAME>: <EFFECT>");
            foreach (Ability passive in current.CombatPassives) sheet.AppendLine($"- {passive.Name}: {passive.Description} [{AbilityModifierSummary(passive)}]");
            AppendCombatCategory(sheet, "Regular Attacks", "regular");
            AppendCombatCategory(sheet, "Special Attacks", "special");
            AppendCombatCategory(sheet, "Signature Attack", "signature");
            sheet.AppendLine("---------------------------------------").AppendLine("INVENTORY").AppendLine("Currency:\n-\n\nKey Items:\n-\n\nEquipment:\n~\n-\n\nClothing:\n-\n\nTrinkets:\n-");
            sheet.AppendLine("---------------------------------------").AppendLine("ACTIVE QUESTS").AppendLine("Name:\nObjective:\n\nCompleted Tasks:\n-\n\nRemaining Tasks:\n-\n\nRewards:\n-\n\nCOMPLETED QUESTS\nName:");
        }
        return sheet.ToString();
    }

    private static string BuildHelpText() => NormalizeHelpText("""
        MIRACLES App Help

        This app stores and runs MIRACLES character sheets, enemy sheets, boss sheets, NPC sheets, skill rolls, and battles. Use the top menu to manage sheets. Use the tabs to edit the selected sheet or run play tools.

        DATA AND PRIVACY

        - MIRACLES stores app data locally on this computer.
        - The app does not use internet services, telemetry, analytics, or remote data feeds.
        - The app only reads files you choose through Import, Upload, or Paste.
        - Uploaded and pasted portraits are copied into MIRACLES local storage.
        - Imported portrait paths are ignored so shared files cannot make the app read unrelated local files.
        - Exports do not include local portrait file paths.

        TOP MENU

        Character
        - Add creates a blank player character.
        - Copy duplicates the selected character with a new internal ID.
        - Import File imports a .MIRACLES or .json character file.
        - Paste Import imports a character from copied MIRACLES sheet text.
        - Export saves the selected character as a .MIRACLES file.
        - Import Campaign Book imports multiple character sheets at once.
        - Export Campaign Book exports all saved character sheets at once.
        - Delete removes the selected character after confirmation.

        Enemy, Boss, and NPC
        - Add creates a blank sheet in that category.
        - Copy duplicates the selected sheet in that category.
        - Import File imports a .MIRACLES or .json enemy-style file into that category.
        - Export saves the selected sheet as a .MIRACLES file.
        - Import Monster/Boss/NPC Book imports multiple sheets for that category.
        - Export Monster/Boss/NPC Book exports all sheets in that category.
        - Delete removes the selected sheet after confirmation.

        CHARACTERS

        1. Open the Character tab.
        2. Use Character > Add, Import File, or Paste Import to create a character.
        3. Use the Characters sub-tab to select the character you want to work on.
        4. The far-left panel shows the selected character's image and profile summary.
        5. Fill Profile, Stats, Abilities, Combat, and Sheet as needed.

        Profile
        - Sheet Type chooses RP, Adventurer RP, or Full RPG.
        - Upload, Paste, and Clear under the image manage the character portrait. The app does not show the local file path.
        - Save Profile stores profile changes.

        Stats
        - During creation, stats can be edited until saved.
        - The app auto-caps stat totals to the level limit. If a value goes too high, the excess is subtracted back out.
        - Choose exactly 3 trained skills during creation.
        - Characters created above Level 1 receive higher-level skill points equal to (level - 1) x (15 + Int).
        - After initial save, trained skill choices lock.
        - During level-up, add exactly 1 stat point and spend skill points equal to 15 + current Int.
        - Confirming a level-up asks: "are you sure? no second chances."

        Abilities
        - Active and Passive Abilities are roleplay/adventure abilities.
        - Add creates a saved ability.
        - Passive ability modifiers can add stats, skills, Evasion, or Max HP.
        - Edit Selected updates the highlighted ability.
        - Delete Selected removes the highlighted ability.

        Combat
        - Elemental Affinity, Resistances, and Weaknesses are used by battle math.
        - Equipment can add stat bonuses, skill bonuses, and equipment resistance when equipped.
        - Passive Skills use the same entry form as passive abilities and can add stats, skills, Evasion, or Max HP.
        - Passive Skills are always factored into battle math.
        - Combat Abilities are the attacks/actions that appear during a battle.
        - Combat Abilities can use fixed damage or optional variable damage such as 2d6+3, d10+Mag, or Evocation+level.
        - Combat Abilities can inflict multiple statuses at once.
        - Check "Inflict statuses on crit only" when statuses should apply only on critical hits.
        - Regular, Special, and Signature abilities are separated by category.

        Sheet
        - Shows a printable-style text sheet for the selected character.
        - Save Text exports the sheet as text.
        - Save Image exports an image version of the sheet.

        ENEMIES, BOSSES, AND NPCS

        1. Open the Enemies tab.
        2. Choose Enemies, Bosses, or NPCs.
        3. Use the Sheets sub-tab to select the sheet.
        4. Use the top menu to add, copy, import, export, or delete sheets.
        5. The far-left panel mirrors the selected enemy, boss, or NPC profile.

        Enemy and Boss sheets
        - Profile stores picture, name, level, HP, status, and notes.
        - Combat stores affinity, resistances, weaknesses, equipment, passive skills, and combat abilities.

        NPC sheets
        - NPCs include the same combat profile.
        - NPCs also include roleplay profile fields, stats, and active/passive adventure abilities.

        IMPORTING AND EXPORTING

        - .MIRACLES files are JSON files with the .MIRACLES extension.
        - Export creates a portable file that can be shared or re-imported.
        - Exports do not include local portrait file paths.
        - Campaign Books batch export/import player characters.
        - Monster Books batch export/import enemies.
        - Boss Books batch export/import bosses.
        - NPC Books batch export/import NPCs.
        - Character > Paste Import reads copied character sheet text in the MIRACLES format.
        - Enemy/Boss/NPC Import File imports enemy-style files into the category you chose.

        ROLLS

        Stat Checks
        - Stats roll a d20.
        - The app adds stat value and modifier to the d20 result.
        - Success is checked against the target number.

        Skill Checks
        - Skills roll a d100.
        - The app compares the roll against skill value plus modifier plus difficulty.
        - Difficulty accepts negative values when a check should be harder.
        - Advantage keeps the better roll. Disadvantage keeps the worse roll.

        BATTLES

        1. Open the Battle tab.
        2. Add saved characters and saved enemies, bosses, or NPCs into turn order.
        3. The top combatant in turn order is the active turn.
        4. The active combatant appears on the far-left panel.
        5. The selected target appears on the far-right target panel.
        6. Select an active ability, target, range band, and situational modifier.
        7. Use Ability rolls and applies MIRACLES combat math.
        8. Next Turn moves the active combatant to the bottom of the order.
        9. Move Up and Move Down manually adjust turn order.
        10. Edit HP/Status manually updates the selected combatant.

        Battle HP colors
        - Red means HP is 0.
        - Yellow means HP is at 25% of maximum HP or lower.

        Combat math summary
        - Hit rolls use 1d100.
        - Hit Formula = range modifier + attacking skill - target evasion + situational modifier + ability/passive modifiers.
        - Rolls above 95 automatically miss.
        - Rolls at or below Luck are critical hits.
        - Damage = base damage x hit result modifier x resistance/weakness modifier.
        - Fixed damage uses the MIRACLES level damage scale. Variable damage is rolled from the formula before crit and resistance are applied.
        - Statuses apply on successful hits unless the ability is set to crit only.
        - Passive skills and equipped equipment bonuses are included automatically.

        GOOD WORKFLOW

        - Create or import sheets first.
        - Save after each major profile, stats, ability, or combat edit.
        - Export important sheets before heavy editing.
        - Use Copy before experimenting with a character, enemy, boss, or NPC.
        - Use Battle only after combat abilities and HP values are set.
        """);

    private static string NormalizeHelpText(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Trim('\n').Split('\n');
        int indent = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.TakeWhile(character => character == ' ').Count())
            .DefaultIfEmpty(0)
            .Min();
        return string.Join(Environment.NewLine, lines.Select(line =>
            line.Length >= indent ? line[indent..].TrimEnd() : line.TrimEnd()));
    }

    private void AppendAbilityLines(StringBuilder sheet, List<Ability> abilities, string category, string fallback)
    {
        bool found = false;
        foreach (Ability ability in abilities.Where(item => item.Category == category))
        {
            sheet.AppendLine($"- {ability.Name}: {ability.Description} [{AbilityModifierSummary(ability)}]");
            found = true;
        }
        if (!found) sheet.AppendLine(fallback);
    }

    private void AppendCombatCategory(StringBuilder sheet, string heading, string category)
    {
        sheet.AppendLine().AppendLine($"{heading}:");
        int index = 1;
        foreach (Ability action in current.CombatActions.Where(item => item.Category == category))
        {
            string statusText = AbilityStatusSummary(action);
            string statusNote = statusText == "none" ? "" : $" [Status: {statusText}]";
            sheet.AppendLine($"{index}) {action.Name}: {AbilityDamageLabel(action)} Dmg ({action.Element} {action.TargetType}/{action.RangeType}): {action.Description}{statusNote}");
            index += 1;
        }
        if (index == 1) sheet.AppendLine("1) <NAME>: X Dmg (AFFINITY TARGET/RANGE): <DESCRIPTION>");
    }

    private void SaveSheetText()
    {
        using var dialog = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"{SanitizeFileName(current.Name)}-sheet.txt" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dialog.FileName, BuildSheetText());
            SetStatus("Saved sheet text.");
        }
    }

    private void SaveSheetImage()
    {
        using var dialog = new SaveFileDialog { Filter = "PNG Image|*.png", FileName = $"{SanitizeFileName(current.Name)}-sheet.png" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        using Bitmap bitmap = RenderSheetBitmap(BuildSheetText());
        bitmap.Save(dialog.FileName, ImageFormat.Png);
        SetStatus("Saved sheet image.");
    }

    private static Bitmap RenderSheetBitmap(string text)
    {
        List<string> lines = WrapLines(text, 72);
        int width = 1400;
        int height = Math.Max(1800, 170 + (lines.Count * 34));
        var bitmap = new Bitmap(width, height);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.FromArgb(255, 253, 247));
        using var border = new Pen(Color.FromArgb(138, 63, 47), 5);
        graphics.DrawRectangle(border, 28, 28, width - 56, height - 56);
        using var titleFont = new Font(FontFamily.GenericSerif, 30, FontStyle.Bold);
        using var bodyFont = new Font(FontFamily.GenericMonospace, 18);
        using var headingFont = new Font(FontFamily.GenericMonospace, 18, FontStyle.Bold);
        using var titleBrush = new SolidBrush(Color.FromArgb(35, 30, 25));
        using var bodyBrush = new SolidBrush(Color.FromArgb(31, 27, 23));
        using var headingBrush = new SolidBrush(Color.FromArgb(111, 44, 30));

        graphics.DrawString("MIRACLES Character Sheet", titleFont, titleBrush, 60, 54);
        int y = 140;
        foreach (string line in lines)
        {
            bool heading = line.All(character => char.IsUpper(character) || char.IsWhiteSpace(character) || character == ':' || character == '-');
            graphics.DrawString(line, heading ? headingFont : bodyFont, heading ? headingBrush : bodyBrush, 60, y);
            y += 34;
        }
        return bitmap;
    }

    private static List<string> WrapLines(string text, int maxChars)
    {
        var lines = new List<string>();
        foreach (string line in text.Replace("\r", "").Split('\n'))
        {
            string remaining = line;
            while (remaining.Length > maxChars)
            {
                int splitAt = remaining.LastIndexOf(' ', maxChars);
                if (splitAt < 1) splitAt = maxChars;
                lines.Add(remaining[..splitAt].TrimEnd());
                remaining = "  " + remaining[splitAt..].TrimStart();
            }
            lines.Add(remaining);
        }
        return lines;
    }

    private int StatTotal() => StatKeys.Sum(stat => current.Stats.GetValueOrDefault(stat, 0));
    private int StatBudget() => StatBudgetForLevel(current.ProgressionMode == "level-up" ? current.PendingLevel : current.Level);
    private int SkillBudget() => 15 + Math.Max(0, current.Stats.GetValueOrDefault("Int", 0));
    private int CreationSkillBudget() => Math.Max(0, current.Level - 1) * SkillBudget();
    private int CurrentSkillDraftBudget() => current.ProgressionMode == "level-up"
        ? SkillBudget()
        : current.ProgressionMode == "creation" ? CreationSkillBudget() : 0;
    private bool SkillDraftIsEditable() => CurrentSkillDraftBudget() > 0;
    private int SkillDraftSpent() => current.SkillDraft.Values.Sum();
    private static int StatBudgetForLevel(int level) => 46 + Math.Max(0, Math.Min(6, level) - 1);
    private static int MaxHpForLevel(int level) => 10 * (int)Math.Pow(2, Math.Max(0, level - 1));
    private static int EffectiveMaxHp(CharacterProfile character) => Math.Max(0, MaxHpForLevel(character.Level) + PassiveMaxHpBonus(character.SheetAbilities) + PassiveMaxHpBonus(character.CombatPassives));
    private static int EffectiveMaxHp(EnemyProfile enemy) => Math.Max(0, enemy.MaxHp + PassiveMaxHpBonus(enemy.SheetAbilities) + PassiveMaxHpBonus(enemy.CombatPassives));
    private static int PassiveMaxHpBonus(IEnumerable<Ability> abilities) => abilities.Where(IsPassiveAbility).Sum(ability => ability.MaxHpModifier);
    private static int PassiveEvasionBonus(IEnumerable<Ability> abilities) => abilities.Where(IsPassiveAbility).Sum(ability => ability.EvasionModifier);
    private static bool IsPassiveAbility(Ability ability) => ability.Category.Equals("passive", StringComparison.OrdinalIgnoreCase)
        || ability.Category.Equals("passive skill", StringComparison.OrdinalIgnoreCase);
    private static int BaseDamageForLevel(int level) => (int)Math.Pow(2, Math.Max(0, level - 1));
    private static int FirstRangeModifier(string rangeModifiers) => rangeModifiers.Split('/').Select(part => int.TryParse(part.Trim(), out int value) ? value : (int?)null).FirstOrDefault(value => value.HasValue) ?? 0;
    private static int RangeModifierAt(string rangeModifiers, int rangeIndex)
    {
        string[] parts = rangeModifiers.Split('/');
        string value = parts.ElementAtOrDefault(rangeIndex)?.Trim() ?? "-";
        return int.TryParse(value, out int parsed) ? parsed : -999;
    }

    private int AbilityBaseDamage(Ability action, int level, IEnumerable<Ability> passives, Func<string, int?> tokenValue, out string detail)
    {
        int abilityBonus = action.DamageModifier;
        int passiveBonus = passives.Sum(ability => ability.DamageModifier);
        if (!string.IsNullOrWhiteSpace(action.DamageFormula))
        {
            int variableDamage = RollDamageFormula(action.DamageFormula, tokenValue, out string formulaDetail);
            int total = Math.Max(0, variableDamage + abilityBonus + passiveBonus);
            detail = $"variable {formulaDetail} + ability {abilityBonus} + passive {passiveBonus} = {total}";
            return total;
        }

        int levelScale = BaseDamageForLevel(level);
        int scaledDamage = action.Damage * levelScale;
        int fixedTotal = Math.Max(0, scaledDamage + abilityBonus + passiveBonus);
        detail = $"fixed {action.Damage} x level scale {levelScale} + ability {abilityBonus} + passive {passiveBonus} = {fixedTotal}";
        return fixedTotal;
    }

    private int RollDamageFormula(string formula, Func<string, int?> tokenValue, out string detail)
    {
        string normalized = formula.Replace(" ", "");
        if (string.IsNullOrWhiteSpace(normalized))
        {
            detail = "empty formula -> 0";
            return 0;
        }

        MatchCollection matches = Regex.Matches(normalized, @"[+-]?[^+-]+");
        var parts = new List<string>();
        int total = 0;
        foreach (Match match in matches)
        {
            string signedTerm = match.Value;
            int sign = signedTerm.StartsWith('-') ? -1 : 1;
            string term = signedTerm.TrimStart('+', '-');
            int value = DamageTermValue(term, tokenValue, out string termDetail);
            total += sign * value;
            parts.Add(sign < 0 ? $"-{termDetail}" : termDetail);
        }

        detail = $"{formula} -> {string.Join(" + ", parts)} = {total}";
        return total;
    }

    private int DamageTermValue(string term, Func<string, int?> tokenValue, out string detail)
    {
        Match dice = Regex.Match(term, @"^(?<count>\d*)d(?<sides>\d+)$", RegexOptions.IgnoreCase);
        if (dice.Success)
        {
            int count = string.IsNullOrWhiteSpace(dice.Groups["count"].Value) ? 1 : ParseInt(dice.Groups["count"].Value, 1);
            int sides = ParseInt(dice.Groups["sides"].Value, 0);
            if (count <= 0 || count > 100 || sides <= 0 || sides > 10000)
            {
                detail = $"{term}?=0";
                return 0;
            }

            var rolls = new List<int>();
            for (int index = 0; index < count; index += 1)
            {
                rolls.Add(random.Next(1, sides + 1));
            }

            int sum = rolls.Sum();
            detail = $"{term}({string.Join(",", rolls)})={sum}";
            return sum;
        }

        if (int.TryParse(term, out int fixedValue))
        {
            detail = fixedValue.ToString();
            return fixedValue;
        }

        int? token = tokenValue(term);
        if (token.HasValue)
        {
            detail = $"{term}={token.Value}";
            return token.Value;
        }

        detail = $"{term}?=0";
        return 0;
    }

    private int? BattleDamageToken(BattleParticipant actor, string token)
    {
        if (TokenEquals(token, "level")) return BattleLevel(actor);
        if (TokenEquals(token, "hp")) return actor.CurrentHp;
        if (TokenEquals(token, "maxhp")) return actor.MaxHp;
        foreach (string stat in StatKeys)
        {
            if (TokenEquals(token, stat)) return BattleStat(actor, stat);
        }
        foreach (SkillDef skill in Skills)
        {
            if (TokenEquals(token, skill.Key) || TokenEquals(token, skill.Label)) return BattleSkillValue(actor, skill);
        }
        return null;
    }

    private int? CurrentCharacterDamageToken(string token)
    {
        if (TokenEquals(token, "level")) return current.Level;
        if (TokenEquals(token, "hp") || TokenEquals(token, "maxhp")) return EffectiveMaxHp(current);
        foreach (string stat in StatKeys)
        {
            if (TokenEquals(token, stat)) return EffectiveStat(current, stat, true);
        }
        foreach (SkillDef skill in Skills)
        {
            if (TokenEquals(token, skill.Key) || TokenEquals(token, skill.Label)) return SkillValue(current, skill, true);
        }
        return null;
    }

    private static bool TokenEquals(string token, string candidate) => NormalizeDamageToken(token) == NormalizeDamageToken(candidate);

    private static string NormalizeDamageToken(string value)
    {
        var builder = new StringBuilder();
        foreach (char character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }
        return builder.ToString();
    }

    private static string DefaultRangeModifiers(string category) => category == "signature" ? "40/40/40/-" : category == "special" ? "35/35/30/-" : "30/30/20/-";
    private static string LabelCase(string value) => string.IsNullOrWhiteSpace(value) ? "" : char.ToUpperInvariant(value[0]) + value[1..];
    private static string SanitizeFileName(string value) => string.Join("-", value.ToLowerInvariant().Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Replace(" ", "-");
    private string ProgressionSummary() => current.ProgressionMode == "creation"
        ? (CreationSkillBudget() > 0 ? $"Creation: stats, trained skills, and {CreationSkillBudget()} higher-level skill points are editable." : "Creation: stats and trained skills are editable.")
        : current.ProgressionMode == "level-up" ? $"Level-up open for Level {current.PendingLevel}. Skill points this level: {SkillBudget()}." : $"Level {current.Level}: stats and trained skills locked.";
    private string[] CheckLabels() => StatKeys.Select(stat => $"Stat: {stat}").Concat(Skills.Select(skill => $"Skill: {skill.Label}")).ToArray();
    private string[] CombatActionLabels() => current.CombatActions.Count == 0 ? ["No saved combat abilities"] : current.CombatActions.Select(action => $"{LabelCase(action.Category)}: {action.Name}").ToArray();
    private string[] CharacterBattleLabels() => characters.Count == 0 ? ["No saved characters"] : characters.Select(character => $"{character.Name} | HP {EffectiveMaxHp(character)} | {character.Type}").ToArray();
    private string[] EnemyBattleLabels() => enemies.Count == 0 ? ["No saved enemies"] : enemies.Select(enemy => $"{LabelCase(EnemyCategory(enemy))}: {enemy.Name} | HP {enemy.CurrentHp}/{EffectiveMaxHp(enemy)}").ToArray();
    private string[] BattleTargetLabels() => battleOrder.Count == 0 ? ["No battle targets"] : battleOrder.Select((participant, index) => $"{index + 1}. {participant.Name} | HP {participant.CurrentHp}/{participant.MaxHp} | Status: {EmptyAsNone(participant.Status)}").ToArray();
    private static Dictionary<string, int> EmptyStatMap() => StatKeys.ToDictionary(stat => stat, _ => 0);
    private static Dictionary<string, int> EmptySkillMap() => Skills.ToDictionary(skill => skill.Key, _ => 0);
    private static string EmptyAsNone(string value) => string.IsNullOrWhiteSpace(value) ? "none" : value;
    private static string EnemyCategory(EnemyProfile enemy) => EnemyCategories.FirstOrDefault(category => category.Equals(enemy.Category, StringComparison.OrdinalIgnoreCase)) ?? "enemy";
    private static bool HasElement(string saved, string element) => saved.Split([',', '/', ';', ' '], StringSplitOptions.RemoveEmptyEntries).Any(item => item.Trim().Equals(element, StringComparison.OrdinalIgnoreCase));
    private static HashSet<string> ReadTopLevelJsonProperties(string raw)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(raw);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase)
                : [];
        }
        catch
        {
            return [];
        }
    }

    private string CopyPictureIntoAppStorage(string sourcePath, string imageKey)
    {
        using var stream = File.OpenRead(sourcePath);
        using Image image = Image.FromStream(stream);
        return SavePictureIntoAppStorage(image, imageKey);
    }

    private string SavePictureIntoAppStorage(Image image, string imageKey)
    {
        string imageDirectory = Path.Combine(appDirectory, "images");
        Directory.CreateDirectory(imageDirectory);
        string imagePath = Path.Combine(imageDirectory, $"{SanitizeFileName(imageKey)}.png");

        // Store a clean app-owned PNG copy so the app never depends on the original source file.
        using var bitmap = new Bitmap(image);
        bitmap.Save(imagePath, ImageFormat.Png);
        return imagePath;
    }

    private bool ClearExternalPictureReferences()
    {
        bool changed = false;
        foreach (CharacterProfile character in characters)
        {
            if (!string.IsNullOrWhiteSpace(character.PicturePath) && !IsAppOwnedPicturePath(character.PicturePath))
            {
                character.PicturePath = "";
                changed = true;
            }
        }
        foreach (EnemyProfile enemy in enemies)
        {
            if (!string.IsNullOrWhiteSpace(enemy.PicturePath) && !IsAppOwnedPicturePath(enemy.PicturePath))
            {
                enemy.PicturePath = "";
                changed = true;
            }
        }
        return changed;
    }

    private bool IsAppOwnedPicturePath(string path)
    {
        try
        {
            string imageDirectory = Path.GetFullPath(Path.Combine(appDirectory, "images"));
            string imageRoot = imageDirectory.EndsWith(Path.DirectorySeparatorChar)
                ? imageDirectory
                : imageDirectory + Path.DirectorySeparatorChar;
            string fullPath = Path.GetFullPath(path);
            return fullPath.StartsWith(imageRoot, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static Image? LoadImageCopy(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            using Image loaded = Image.FromStream(stream);
            return new Bitmap(loaded);
        }
        catch
        {
            return null;
        }
    }

    private static void SetPictureImage(PictureBox picture, string path)
    {
        string key = PictureCacheKey(path);
        if (Equals(picture.Tag, key))
        {
            return;
        }

        Image? previous = picture.Image;
        picture.Image = LoadImageCopy(path);
        picture.Tag = key;
        previous?.Dispose();
    }

    private static void ClearPictureImage(PictureBox picture)
    {
        if (picture.Image is null && string.IsNullOrEmpty(picture.Tag as string))
        {
            return;
        }

        Image? previous = picture.Image;
        picture.Image = null;
        picture.Tag = "";
        previous?.Dispose();
    }

    private static string PictureCacheKey(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return "";
        }

        try
        {
            string fullPath = Path.GetFullPath(path);
            return $"{fullPath}|{File.GetLastWriteTimeUtc(fullPath).Ticks}";
        }
        catch
        {
            return path;
        }
    }

    private void SetStatus(string message)
    {
        status.Text = message;
    }

    private static void ReplaceItems(ComboBox comboBox, string[] values)
    {
        string previous = comboBox.Text;
        comboBox.Items.Clear();
        comboBox.Items.AddRange(values);
        comboBox.SelectedIndex = Math.Max(0, Array.IndexOf(values, previous));
    }

    private static Label Title(string text) => new() { Text = text, AutoSize = true, Font = new Font(FontFamily.GenericSansSerif, 24, FontStyle.Bold), Padding = new Padding(0, 0, 0, 8) };
    private static Label Section(string text) => new() { Text = text, AutoSize = true, Font = new Font(FontFamily.GenericSansSerif, 16, FontStyle.Bold), Padding = new Padding(0, 10, 0, 8) };
    private static Label TextLine(string text) => new() { Text = text, AutoSize = true, Padding = new Padding(0, 4, 0, 4) };
    private static Button Button(string text, EventHandler handler) { var button = new Button { Text = text, AutoSize = true, Padding = new Padding(8, 4, 8, 4) }; button.Click += handler; return button; }
    private static Button FillButton(string text, EventHandler handler) { var button = new Button { Text = text, Dock = DockStyle.Fill, AutoSize = false, Margin = new Padding(3), Padding = new Padding(6, 3, 6, 3) }; button.Click += handler; return button; }
    private static ComboBox DropDown(string[] items) { var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, MinimumSize = new Size(120, 0) }; comboBox.Items.AddRange(items); if (items.Length > 0) comboBox.SelectedIndex = 0; return comboBox; }
    private static NumericUpDown NumberBox(int min, int max)
    {
        var box = new NumericUpDown { Minimum = min, Maximum = max, Width = 90, InterceptArrowKeys = true };
        DisableMouseWheelValueChanges(box);
        box.KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.KeyCode == Keys.Enter)
            {
                box.Parent?.Focus();
                eventArgs.SuppressKeyPress = true;
            }
        };
        return box;
    }
    private static void DisableMouseWheelValueChanges(NumericUpDown box)
    {
        box.MouseWheel += (_, eventArgs) =>
        {
            if (eventArgs is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        };
    }
    private static void SetNumber(NumericUpDown box, int value) => box.Value = Math.Max(box.Minimum, Math.Min(box.Maximum, value));
    private static FlowLayoutPanel Flow() => new() { AutoSize = true, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
    private static FlowLayoutPanel Stack() => new() { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
    private static FlowLayoutPanel StackScroll()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(14) };
        panel.Resize += (_, _) => ResizeStackChildren(panel);
        panel.ControlAdded += (_, _) => ResizeStackChildren(panel);
        return panel;
    }
    private static string SingularTitle(string value) => value.EndsWith("ies", StringComparison.OrdinalIgnoreCase) ? value[..^3] + "y" : value.TrimEnd('s');
    private static Control CompactField(string label, Control control)
    {
        control.Dock = DockStyle.Fill;
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 6, 4)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(new Label { Text = label, AutoSize = true }, 0, 0);
        panel.Controls.Add(control, 0, 1);
        return panel;
    }
    private static Control Field(string label, Control control)
    {
        control.Dock = DockStyle.Fill;
        var panel = new TableLayoutPanel
        {
            Width = 820,
            Height = Math.Max(36, control.Height + 8),
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 3, 0, 3)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
        panel.Controls.Add(control, 1, 0);
        return panel;
    }

    private static void ResizeStackChildren(FlowLayoutPanel panel)
    {
        int width = Math.Max(220, panel.ClientSize.Width - panel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 8);
        foreach (Control child in panel.Controls)
        {
            if (child is Label)
            {
                continue;
            }
            if (child.AutoSize && child is FlowLayoutPanel)
            {
                child.MaximumSize = new Size(width, 0);
                continue;
            }
            child.Width = width;
        }
    }
}

public sealed class HelpDialog : Form
{
    private readonly TextBox helpText = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        WordWrap = true,
        Font = new Font(FontFamily.GenericSansSerif, 10)
    };

    public HelpDialog(string text)
    {
        Text = "MIRACLES App Help";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(680, 520);
        Width = 860;
        Height = 720;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(12)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);

        helpText.Text = text;
        layout.Controls.Add(helpText, 0, 0);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 8, 0, 0)
        };
        var copy = new Button { Text = "Copy Help Text", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        copy.Click += (_, _) => Clipboard.SetText(helpText.Text);
        buttons.Controls.Add(copy);

        var close = new Button { Text = "Close", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        close.Click += (_, _) => Close();
        buttons.Controls.Add(close);
        layout.Controls.Add(buttons, 0, 1);
    }
}

public sealed class AbilityDialog : Form
{
    private static readonly string[] SkillKeys = ["enchantment", "evocation", "thaumaturgy", "crafting", "medical", "science", "rangedWeapons", "sneak", "advancedWeapons", "explosives", "lockpick", "barter", "conversation", "unarmed", "survival", "meleeWeapons"];
    private static readonly string[] Elements = ["PHY", "ENE", "PSY", "FIR", "ICE", "WIN", "LNG", "LIG", "DAR", "ALM"];
    private static readonly string[] Targets = ["S", "I", "T", "G"];
    private static readonly string[] Ranges = ["M", "R", "D", "L"];
    private static readonly string[] Statuses = ["none", "break", "topple", "weaken", "sealed", "rage", "bleed", "poison", "immolate", "stun", "sleep", "frozen", "dizzy", "blind", "confusion"];
    private static readonly string[] StatKeys = ["", "Mag", "Int", "Ref", "Awr", "Cha", "Lck", "End", "Str"];
    private static readonly string[] SkillModifierKeys = ["" , "enchantment", "evocation", "thaumaturgy", "crafting", "medical", "science", "rangedWeapons", "sneak", "advancedWeapons", "explosives", "lockpick", "barter", "conversation", "unarmed", "survival", "meleeWeapons"];

    private readonly TextBox name = new() { Width = 320 };
    private readonly TextBox description = new() { Width = 420, Multiline = true, Height = 80 };
    private readonly ComboBox skill = DropDown(SkillKeys);
    private readonly ComboBox element = DropDown(Elements);
    private readonly ComboBox target = DropDown(Targets);
    private readonly ComboBox range = DropDown(Ranges);
    private readonly TextBox modifiers = new() { Width = 160 };
    private readonly NumericUpDown damage = NumberBox(0, 999);
    private readonly TextBox damageFormula = new() { Width = 220, PlaceholderText = "optional, e.g. 2d6+Mag" };
    private readonly CheckedListBox statuses = StatusChecklist();
    private readonly CheckBox statusOnCritOnly = new() { Text = "Inflict statuses on crit only", AutoSize = true };
    private readonly NumericUpDown hitModifier = ModifierBox();
    private readonly NumericUpDown damageModifier = ModifierBox();
    private readonly NumericUpDown evasionModifier = ModifierBox();
    private readonly ComboBox statModifierKey = DropDown(StatKeys);
    private readonly NumericUpDown statModifier = ModifierBox();
    private readonly ComboBox skillModifierKey = DropDown(SkillModifierKeys);
    private readonly NumericUpDown skillModifier = ModifierBox();
    private readonly NumericUpDown maxHpModifier = ModifierBox();

    public Ability Ability { get; private set; }

    public AbilityDialog(Ability ability, bool combat, string title)
    {
        Ability = ability;
        Text = $"MIRACLES {title}";
        StartPosition = FormStartPosition.CenterParent;
        Width = 620;
        Height = combat ? 720 : 430;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), AutoScroll = true };
        Controls.Add(panel);

        name.Text = ability.Name;
        description.Text = ability.Description;
        skill.SelectedItem = ability.SkillKey;
        element.SelectedItem = ability.Element;
        target.SelectedItem = ability.TargetType;
        range.SelectedItem = ability.RangeType;
        modifiers.Text = ability.RangeModifiers;
        damage.Value = Math.Max(damage.Minimum, Math.Min(damage.Maximum, ability.Damage));
        damageFormula.Text = ability.DamageFormula ?? "";
        SetCheckedStatuses(statuses, ability.StatusKey);
        statusOnCritOnly.Checked = ability.StatusOnCritOnly;
        hitModifier.Value = ClampModifier(ability.HitModifier);
        damageModifier.Value = ClampModifier(ability.DamageModifier);
        evasionModifier.Value = ClampModifier(ability.EvasionModifier);
        statModifierKey.SelectedItem = ability.StatModifierKey;
        statModifier.Value = ClampModifier(ability.StatModifier);
        skillModifierKey.SelectedItem = ability.SkillModifierKey;
        skillModifier.Value = ClampModifier(ability.SkillModifier);
        maxHpModifier.Value = ClampModifier(ability.MaxHpModifier);

        panel.Controls.Add(Field("Name", name));
        if (combat)
        {
            panel.Controls.Add(Field("Skill", skill));
            panel.Controls.Add(Field("Element", element));
            panel.Controls.Add(Field("Target", target));
            panel.Controls.Add(Field("Range", range));
            panel.Controls.Add(Field("Range Modifiers", modifiers));
            panel.Controls.Add(Field("Damage", damage));
            panel.Controls.Add(Field("Variable Damage", damageFormula));
            panel.Controls.Add(Field("Statuses", statuses));
            panel.Controls.Add(Field("", statusOnCritOnly));
            panel.Controls.Add(Field("Hit Modifier", hitModifier));
            panel.Controls.Add(Field("Damage Modifier", damageModifier));
            panel.Controls.Add(Field("Evasion Modifier", evasionModifier));
            panel.Controls.Add(Field("Stat Modifier", statModifierKey));
            panel.Controls.Add(Field("Stat Value", statModifier));
            panel.Controls.Add(Field("Skill Modifier", skillModifierKey));
            panel.Controls.Add(Field("Skill Value", skillModifier));
            panel.Controls.Add(Field("Max HP Modifier", maxHpModifier));
        }
        else
        {
            panel.Controls.Add(Field("Stat Modifier", statModifierKey));
            panel.Controls.Add(Field("Stat Value", statModifier));
            panel.Controls.Add(Field("Skill Modifier", skillModifierKey));
            panel.Controls.Add(Field("Skill Value", skillModifier));
            panel.Controls.Add(Field("Evasion Modifier", evasionModifier));
            panel.Controls.Add(Field("Max HP Modifier", maxHpModifier));
        }
        panel.Controls.Add(Field("Description", description));

        var buttons = new FlowLayoutPanel { AutoSize = true };
        var save = new Button { Text = "Save", AutoSize = true };
        save.Click += (_, _) =>
        {
            Ability.Name = string.IsNullOrWhiteSpace(name.Text) ? "Unnamed Ability" : name.Text.Trim();
            Ability.Description = description.Text;
            if (combat)
            {
                Ability.SkillKey = skill.Text;
                Ability.Element = element.Text;
                Ability.TargetType = target.Text;
                Ability.RangeType = range.Text;
                Ability.RangeModifiers = string.IsNullOrWhiteSpace(modifiers.Text) ? "30/30/20/-" : modifiers.Text;
                Ability.Damage = (int)damage.Value;
                Ability.DamageFormula = damageFormula.Text.Trim();
                Ability.StatusKey = CheckedStatuses(statuses);
                Ability.StatusOnCritOnly = statusOnCritOnly.Checked;
                Ability.HitModifier = (int)hitModifier.Value;
                Ability.DamageModifier = (int)damageModifier.Value;
                Ability.EvasionModifier = (int)evasionModifier.Value;
            }
            else
            {
                Ability.SkillKey = "";
                Ability.Element = "PHY";
                Ability.TargetType = "I";
                Ability.RangeType = "R";
                Ability.RangeModifiers = "";
                Ability.Damage = 0;
                Ability.DamageFormula = "";
                Ability.StatusKey = "none";
                Ability.StatusOnCritOnly = false;
                Ability.HitModifier = 0;
                Ability.DamageModifier = 0;
                Ability.EvasionModifier = (int)evasionModifier.Value;
            }
            Ability.StatModifierKey = statModifierKey.Text;
            Ability.StatModifier = (int)statModifier.Value;
            Ability.SkillModifierKey = skillModifierKey.Text;
            Ability.SkillModifier = (int)skillModifier.Value;
            Ability.MaxHpModifier = (int)maxHpModifier.Value;
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(save);

        var cancel = new Button { Text = "Cancel", AutoSize = true };
        cancel.Click += (_, _) => Close();
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
    }

    private static ComboBox DropDown(string[] values)
    {
        var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        comboBox.Items.AddRange(values);
        comboBox.SelectedIndex = 0;
        return comboBox;
    }

    private static CheckedListBox StatusChecklist()
    {
        var list = new CheckedListBox
        {
            Width = 220,
            Height = 112,
            CheckOnClick = true
        };
        list.Items.AddRange(Statuses.Where(status => !status.Equals("none", StringComparison.OrdinalIgnoreCase)).Cast<object>().ToArray());
        return list;
    }

    private static string CheckedStatuses(CheckedListBox list)
    {
        string[] selected = list.CheckedItems
            .Cast<object>()
            .Select(item => item.ToString())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Cast<string>()
            .ToArray();
        return selected.Length == 0 ? "none" : string.Join(", ", selected);
    }

    private static void SetCheckedStatuses(CheckedListBox list, string saved)
    {
        HashSet<string> selected = (saved ?? "").Split([',', '/', ';', '|', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Where(status => !status.Equals("none", StringComparison.OrdinalIgnoreCase))
            .Select(status => status.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < list.Items.Count; index += 1)
        {
            string value = list.Items[index]?.ToString() ?? "";
            list.SetItemChecked(index, selected.Contains(value));
        }
    }

    private static NumericUpDown NumberBox(int min, int max)
    {
        var box = new NumericUpDown { Minimum = min, Maximum = max, Width = 80 };
        DisableMouseWheelValueChanges(box);
        return box;
    }

    private static NumericUpDown ModifierBox() => NumberBox(-999, 999);
    private static int ClampModifier(int value) => Math.Max(-999, Math.Min(999, value));

    private static void DisableMouseWheelValueChanges(NumericUpDown box)
    {
        box.MouseWheel += (_, eventArgs) =>
        {
            if (eventArgs is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        };
    }

    private static Control Field(string label, Control control)
    {
        var panel = new FlowLayoutPanel { AutoSize = true };
        panel.Controls.Add(new Label { Text = label, Width = 130, Padding = new Padding(0, 6, 0, 0) });
        panel.Controls.Add(control);
        return panel;
    }
}

public sealed class EquipmentDialog : Form
{
    private static readonly string[] StatKeys = ["", "Mag", "Int", "Ref", "Awr", "Cha", "Lck", "End", "Str"];
    private static readonly string[] SkillKeys = ["", "enchantment", "evocation", "thaumaturgy", "crafting", "medical", "science", "rangedWeapons", "sneak", "advancedWeapons", "explosives", "lockpick", "barter", "conversation", "unarmed", "survival", "meleeWeapons"];
    private static readonly string[] Elements = ["", "PHY", "ENE", "PSY", "FIR", "ICE", "WIN", "LNG", "LIG", "DAR", "ALM"];

    private readonly TextBox name = new() { Width = 360 };
    private readonly TextBox effect = new() { Width = 420, Height = 80, Multiline = true };
    private readonly CheckBox equipped = new() { Text = "Equipped", Checked = true, AutoSize = true };
    private readonly ComboBox statKey = DropDown(StatKeys);
    private readonly NumericUpDown statBonus = NumberBox(-99, 99);
    private readonly ComboBox skillKey = DropDown(SkillKeys);
    private readonly NumericUpDown skillBonus = NumberBox(-999, 999);
    private readonly ComboBox resistance = DropDown(Elements);

    public EquipmentItem Item { get; private set; }

    public EquipmentDialog(EquipmentItem item)
    {
        Item = item;
        Text = "MIRACLES Equipment";
        StartPosition = FormStartPosition.CenterParent;
        Width = 620;
        Height = 430;

        name.Text = item.Name;
        effect.Text = item.Effect;
        equipped.Checked = item.Equipped;
        statKey.SelectedItem = item.StatKey;
        statBonus.Value = Math.Max(statBonus.Minimum, Math.Min(statBonus.Maximum, item.StatBonus));
        skillKey.SelectedItem = item.SkillKey;
        skillBonus.Value = Math.Max(skillBonus.Minimum, Math.Min(skillBonus.Maximum, item.SkillBonus));
        resistance.SelectedItem = item.ResistanceElement;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12), AutoScroll = true };
        Controls.Add(panel);
        panel.Controls.Add(Field("Name", name));
        panel.Controls.Add(Field("Effect", effect));
        panel.Controls.Add(equipped);
        panel.Controls.Add(Field("Stat Bonus", statKey));
        panel.Controls.Add(Field("Stat Value", statBonus));
        panel.Controls.Add(Field("Skill Bonus", skillKey));
        panel.Controls.Add(Field("Skill Value", skillBonus));
        panel.Controls.Add(Field("Resistance", resistance));

        var buttons = new FlowLayoutPanel { AutoSize = true };
        var save = new Button { Text = "Save", AutoSize = true };
        save.Click += (_, _) =>
        {
            Item.Name = string.IsNullOrWhiteSpace(name.Text) ? "Unnamed Equipment" : name.Text.Trim();
            Item.Effect = effect.Text;
            Item.Equipped = equipped.Checked;
            Item.StatKey = statKey.Text;
            Item.StatBonus = (int)statBonus.Value;
            Item.SkillKey = skillKey.Text;
            Item.SkillBonus = (int)skillBonus.Value;
            Item.ResistanceElement = resistance.Text;
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(save);

        var cancel = new Button { Text = "Cancel", AutoSize = true };
        cancel.Click += (_, _) => Close();
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
    }

    private static ComboBox DropDown(string[] values)
    {
        var comboBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        comboBox.Items.AddRange(values);
        comboBox.SelectedIndex = 0;
        return comboBox;
    }

    private static NumericUpDown NumberBox(int min, int max)
    {
        var box = new NumericUpDown { Minimum = min, Maximum = max, Width = 80 };
        DisableMouseWheelValueChanges(box);
        return box;
    }

    private static void DisableMouseWheelValueChanges(NumericUpDown box)
    {
        box.MouseWheel += (_, eventArgs) =>
        {
            if (eventArgs is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        };
    }

    private static Control Field(string label, Control control)
    {
        var panel = new FlowLayoutPanel { AutoSize = true };
        panel.Controls.Add(new Label { Text = label, Width = 120, Padding = new Padding(0, 6, 0, 0) });
        panel.Controls.Add(control);
        return panel;
    }
}

public sealed class BattleStatsDialog : Form
{
    private readonly NumericUpDown maxHp = NumberBox(0, 99999);
    private readonly NumericUpDown currentHp = NumberBox(0, 99999);
    private readonly TextBox status = new() { Width = 320 };

    public BattleParticipant Participant { get; private set; }

    public BattleStatsDialog(BattleParticipant participant)
    {
        Participant = participant.Clone();
        Text = $"Battle Stats: {participant.Name}";
        StartPosition = FormStartPosition.CenterParent;
        Width = 520;
        Height = 250;

        maxHp.Value = Math.Max(maxHp.Minimum, Math.Min(maxHp.Maximum, participant.MaxHp));
        currentHp.Value = Math.Max(currentHp.Minimum, Math.Min(currentHp.Maximum, participant.CurrentHp));
        status.Text = participant.Status;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
        Controls.Add(panel);
        panel.Controls.Add(Field("Max HP", maxHp));
        panel.Controls.Add(Field("Current HP", currentHp));
        panel.Controls.Add(Field("Status", status));

        var buttons = new FlowLayoutPanel { AutoSize = true };
        var save = new Button { Text = "Save", AutoSize = true };
        save.Click += (_, _) =>
        {
            Participant.MaxHp = (int)maxHp.Value;
            Participant.CurrentHp = Math.Min((int)currentHp.Value, Participant.MaxHp);
            Participant.Status = status.Text;
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(save);
        var cancel = new Button { Text = "Cancel", AutoSize = true };
        cancel.Click += (_, _) => Close();
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
    }

    private static Control Field(string label, Control control)
    {
        var panel = new FlowLayoutPanel { AutoSize = true };
        panel.Controls.Add(new Label { Text = label, Width = 120, Padding = new Padding(0, 6, 0, 0) });
        panel.Controls.Add(control);
        return panel;
    }

    private static NumericUpDown NumberBox(int min, int max)
    {
        var box = new NumericUpDown { Minimum = min, Maximum = max, Width = 100 };
        box.MouseWheel += (_, eventArgs) =>
        {
            if (eventArgs is HandledMouseEventArgs handled)
            {
                handled.Handled = true;
            }
        };
        return box;
    }
}

public sealed class PasteImportDialog : Form
{
    private readonly TextBox text = new()
    {
        Width = 720,
        Height = 520,
        Multiline = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        Font = new Font(FontFamily.GenericMonospace, 10)
    };

    public string PastedText => text.Text;

    public PasteImportDialog()
    {
        Text = "Paste MIRACLES Sheet";
        StartPosition = FormStartPosition.CenterParent;
        Width = 780;
        Height = 650;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
        Controls.Add(panel);
        panel.Controls.Add(new Label { Text = "Paste a MIRACLES character sheet in the official text format.", AutoSize = true });
        panel.Controls.Add(text);

        var buttons = new FlowLayoutPanel { AutoSize = true };
        var import = new Button { Text = "Import", AutoSize = true };
        import.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };
        buttons.Controls.Add(import);
        var cancel = new Button { Text = "Cancel", AutoSize = true };
        cancel.Click += (_, _) => Close();
        buttons.Controls.Add(cancel);
        panel.Controls.Add(buttons);
    }
}

public sealed record SkillDef(string Key, string Label, string Stat, string Prefix);

public sealed class AppState
{
    public List<CharacterProfile> Characters { get; set; } = [];
    public List<EnemyProfile> Enemies { get; set; } = [];
}

public sealed class MiraclesFile
{
    public string Format { get; set; } = "MIRACLES";
    public string Version { get; set; } = "0.1.0";
    public string Kind { get; set; } = "";
    public CharacterProfile? Character { get; set; }
    public EnemyProfile? Enemy { get; set; }
}

public sealed class MiraclesBook
{
    public string Format { get; set; } = "MIRACLES";
    public string Version { get; set; } = "0.1.0";
    public string Kind { get; set; } = "";
    public List<CharacterProfile> Characters { get; set; } = [];
    public List<EnemyProfile> Enemies { get; set; } = [];
}

public sealed class Ability
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public string Category { get; set; } = "active";
    public string SkillKey { get; set; } = "evocation";
    public string Element { get; set; } = "PHY";
    public string TargetType { get; set; } = "I";
    public string RangeType { get; set; } = "R";
    public string RangeModifiers { get; set; } = "30/30/20/-";
    public int Damage { get; set; } = 1;
    public string DamageFormula { get; set; } = "";
    public string StatusKey { get; set; } = "none";
    public bool StatusOnCritOnly { get; set; }
    public int HitModifier { get; set; }
    public int DamageModifier { get; set; }
    public int EvasionModifier { get; set; }
    public string StatModifierKey { get; set; } = "";
    public int StatModifier { get; set; }
    public string SkillModifierKey { get; set; } = "";
    public int SkillModifier { get; set; }
    public int MaxHpModifier { get; set; }
    public string Description { get; set; } = "";

    public Ability Clone() => (Ability)MemberwiseClone();
}

public sealed class EquipmentItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public string Effect { get; set; } = "";
    public bool Equipped { get; set; } = true;
    public string StatKey { get; set; } = "";
    public int StatBonus { get; set; }
    public string SkillKey { get; set; } = "";
    public int SkillBonus { get; set; }
    public string ResistanceElement { get; set; } = "";

    public EquipmentItem Clone() => (EquipmentItem)MemberwiseClone();
}

public sealed class CharacterProfile
{
    public static readonly string[] ProfileKeys = ["Name", "Age", "Height", "Weight", "Species", "Gender (Pronouns)", "Sexuality", "Personality"];

    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Type { get; set; } = "RP";
    public string PicturePath { get; set; } = "";
    public Dictionary<string, string> Profile { get; set; } = ProfileKeys.ToDictionary(key => key, _ => "");
    public int Level { get; set; } = 1;
    public int PendingLevel { get; set; }
    public Dictionary<string, int> Stats { get; set; } = MainFormAccessor.EmptyStatMap();
    public Dictionary<string, int> BaseStats { get; set; } = [];
    public HashSet<string> TrainedSkills { get; set; } = [];
    public Dictionary<string, int> SkillBonuses { get; set; } = MainFormAccessor.EmptySkillMap();
    public Dictionary<string, int> SkillDraft { get; set; } = MainFormAccessor.EmptySkillMap();
    public List<string> SkillHistory { get; set; } = [];
    public string ProgressionMode { get; set; } = "creation";
    public string Affinity { get; set; } = "";
    public string Resistances { get; set; } = "";
    public string Weaknesses { get; set; } = "";
    public string Equipment { get; set; } = "";
    public List<EquipmentItem> EquipmentItems { get; set; } = [];
    public List<Ability> SheetAbilities { get; set; } = [];
    public List<Ability> CombatPassives { get; set; } = [];
    public List<Ability> CombatActions { get; set; } = [];

    public string Name => string.IsNullOrWhiteSpace(Profile.GetValueOrDefault("Name", "")) ? "Unnamed Character" : Profile["Name"].Trim();
    public static CharacterProfile Blank() => new();
    public CharacterProfile Clone() => new()
    {
        Id = Id,
        Type = Type,
        PicturePath = PicturePath,
        Profile = new Dictionary<string, string>(Profile),
        Level = Level,
        PendingLevel = PendingLevel,
        Stats = new Dictionary<string, int>(Stats),
        BaseStats = new Dictionary<string, int>(BaseStats),
        TrainedSkills = new HashSet<string>(TrainedSkills),
        SkillBonuses = new Dictionary<string, int>(SkillBonuses),
        SkillDraft = new Dictionary<string, int>(SkillDraft),
        SkillHistory = SkillHistory.ToList(),
        ProgressionMode = ProgressionMode,
        Affinity = Affinity,
        Resistances = Resistances,
        Weaknesses = Weaknesses,
        Equipment = Equipment,
        EquipmentItems = EquipmentItems.Select(item => item.Clone()).ToList(),
        SheetAbilities = SheetAbilities.Select(ability => ability.Clone()).ToList(),
        CombatPassives = CombatPassives.Select(ability => ability.Clone()).ToList(),
        CombatActions = CombatActions.Select(ability => ability.Clone()).ToList()
    };
}

public sealed class EnemyProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Category { get; set; } = "enemy";
    public string Name { get; set; } = "Blank Enemy";
    public string PicturePath { get; set; } = "";
    public Dictionary<string, string> Profile { get; set; } = CharacterProfile.ProfileKeys.ToDictionary(key => key, _ => "");
    public Dictionary<string, int> Stats { get; set; } = MainFormAccessor.EmptyStatMap();
    public int Level { get; set; } = 1;
    public int MaxHp { get; set; } = 10;
    public int CurrentHp { get; set; } = 10;
    public string Status { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Affinity { get; set; } = "";
    public string Resistances { get; set; } = "";
    public string Weaknesses { get; set; } = "";
    public string Equipment { get; set; } = "";
    public List<EquipmentItem> EquipmentItems { get; set; } = [];
    public List<Ability> SheetAbilities { get; set; } = [];
    public List<Ability> CombatPassives { get; set; } = [];
    public List<Ability> CombatActions { get; set; } = [];

    public static EnemyProfile Blank() => new();
    public EnemyProfile Clone() => new()
    {
        Id = Id,
        Category = Category,
        Name = Name,
        PicturePath = PicturePath,
        Profile = new Dictionary<string, string>(Profile),
        Stats = new Dictionary<string, int>(Stats),
        Level = Level,
        MaxHp = MaxHp,
        CurrentHp = CurrentHp,
        Status = Status,
        Notes = Notes,
        Affinity = Affinity,
        Resistances = Resistances,
        Weaknesses = Weaknesses,
        Equipment = Equipment,
        EquipmentItems = EquipmentItems.Select(item => item.Clone()).ToList(),
        SheetAbilities = SheetAbilities.Select(action => action.Clone()).ToList(),
        CombatPassives = CombatPassives.Select(action => action.Clone()).ToList(),
        CombatActions = CombatActions.Select(action => action.Clone()).ToList()
    };
}

public sealed class BattleParticipant
{
    public string Kind { get; set; } = "character";
    public string SourceId { get; set; } = "";
    public string Name { get; set; } = "";
    public int MaxHp { get; set; }
    public int CurrentHp { get; set; }
    public string Status { get; set; } = "";

    public static BattleParticipant FromCharacter(CharacterProfile character, int maxHp) => new()
    {
        Kind = "character",
        SourceId = character.Id,
        Name = character.Name,
        MaxHp = maxHp,
        CurrentHp = maxHp,
        Status = ""
    };

    public static BattleParticipant FromEnemy(EnemyProfile enemy, int maxHp) => new()
    {
        Kind = "enemy",
        SourceId = enemy.Id,
        Name = enemy.Name,
        MaxHp = maxHp,
        CurrentHp = Math.Min(enemy.CurrentHp, maxHp),
        Status = enemy.Status
    };

    public BattleParticipant Clone() => (BattleParticipant)MemberwiseClone();
}

internal static class MainFormAccessor
{
    private static readonly string[] StatKeys = ["Mag", "Int", "Ref", "Awr", "Cha", "Lck", "End", "Str"];
    private static readonly string[] SkillKeys = ["enchantment", "evocation", "thaumaturgy", "crafting", "medical", "science", "rangedWeapons", "sneak", "advancedWeapons", "explosives", "lockpick", "barter", "conversation", "unarmed", "survival", "meleeWeapons"];
    public static Dictionary<string, int> EmptyStatMap() => StatKeys.ToDictionary(stat => stat, _ => 0);
    public static Dictionary<string, int> EmptySkillMap() => SkillKeys.ToDictionary(skill => skill, _ => 0);
}
