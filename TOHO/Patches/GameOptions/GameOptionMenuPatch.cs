using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using TMPro;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace TOHO;

[HarmonyPatch(typeof(GameSettingMenu))]
public static class GameSettingMenuPatch
{
    public static GameOptionsMenu ModSettingsTab;
    public static GameOptionsMenu VanillaSettingsTab;
    public static GameOptionsMenu RoleSettingsTab;
    public static GameOptionsMenu GameModeTab;

    public static PassiveButton ModSettingsButton;
    public static PassiveButton VanillaSettingsButton;
    public static PassiveButton RoleSettingsButton;
    public static PassiveButton ExtensionButton;

    public static List<GameObject> CrewmateObjects = [];
    public static List<GameObject> ImpostorObjects = [];
    public static List<GameObject> NeutralObjects = [];
    public static List<GameObject> CovenObjects = [];
    public static List<GameObject> ModifierObjects = [];
    public static List<GameObject> ModSettingObjects = [];
    public static Dictionary<GameObject, GameMode> GmObjects = [];
    
    public static List<RoleOptionItem> CrewmateSettings = [];
    public static List<RoleOptionItem> ImpostorSettings = [];
    public static List<RoleOptionItem> NeutralSettings = [];
    public static List<RoleOptionItem> CovenSettings = [];
    public static List<RoleOptionItem> ModifierSettings = [];
    
    public static List<BooleanOptionItem> BoolModSettings = [];
    public static List<NumberOptionItem> NumberModSettings = [];
    public static List<StringOptionItem> StringModSettings = [];
    
    public static Dictionary<BooleanOptionItem, GameMode> BoolGmSettings = [];
    public static Dictionary<NumberOptionItem, GameMode> NumberGmSettings = [];
    public static Dictionary<StringOptionItem, GameMode> StringGmSettings = [];

    
    private static bool ModSettingsInitialized;
    private static bool RoleSettingsInitialized;
    private static bool GmSettingsInitialized;

    [HarmonyPatch(nameof(GameSettingMenu.Start)), HarmonyPostfix]
    public static void StartPostfix(GameSettingMenu __instance)
    {
        ModSettingsInitialized = false;
        RoleSettingsInitialized = false;

        foreach (var obj in ModSettingObjects)
        {
            Object.Destroy(obj);
        }
        foreach (var obj in CrewmateObjects)
        {
            Object.Destroy(obj);
        }
        foreach (var obj in ImpostorObjects)
        {
            Object.Destroy(obj);
        }
        foreach (var obj in NeutralObjects)
        {
            Object.Destroy(obj);
        }
        foreach (var obj in CovenObjects)
        {
            Object.Destroy(obj);
        }
        foreach (var obj in ModifierObjects)
        {
            Object.Destroy(obj);
        }
        
        ModSettingObjects.Clear();
        CrewmateObjects.Clear();
        ImpostorObjects.Clear();
        NeutralObjects.Clear();
        CovenObjects.Clear();
        ModifierObjects.Clear();
        
        Main.Logger.LogInfo("[Settings] StartPostfix entered!");
        
        __instance.GamePresetsButton.gameObject.SetActive(false);
        __instance.GameSettingsButton.gameObject.SetActive(false);
        __instance.RoleSettingsButton.gameObject.SetActive(false);

        __instance.PresetsTab.gameObject.SetActive(false);
        __instance.RoleSettingsTab.gameObject.SetActive(false);
        __instance.GameSettingsTab.gameObject.SetActive(false);
        
        VanillaSettingsButton = Object.Instantiate(__instance.GamePresetsButton, __instance.GamePresetsButton.transform.parent);
        ModSettingsButton = Object.Instantiate(__instance.GamePresetsButton, __instance.GamePresetsButton.transform.parent);
        RoleSettingsButton = Object.Instantiate(__instance.GamePresetsButton, __instance.GamePresetsButton.transform.parent);
        ExtensionButton = Object.Instantiate(__instance.GamePresetsButton, __instance.GamePresetsButton.transform.parent);
        
        Vector3 scale = VanillaSettingsButton.transform.localScale;
        VanillaSettingsButton.transform.localScale = new Vector3(scale.x, scale.y * 0.75f, scale.z);
        VanillaSettingsButton.transform.localPosition -= new Vector3(0f, (1 * 0.5f) - 0.5f, 0f);
        
        ModSettingsButton.transform.localScale = new Vector3(scale.x, scale.y * 0.75f, scale.z);
        ModSettingsButton.transform.localPosition -= new Vector3(0f, (2 * 0.5f) - 0.5f, 0f);
        
        RoleSettingsButton.transform.localScale = new Vector3(scale.x, scale.y * 0.75f, scale.z);
        RoleSettingsButton.transform.localPosition -= new Vector3(0f, (3 * 0.5f) - 0.5f, 0f);
        
        ExtensionButton.transform.localScale = new Vector3(scale.x, scale.y * 0.75f, scale.z);
        ExtensionButton.transform.localPosition -= new Vector3(0f, (4 * 0.5f) - 0.5f, 0f);
                
        VanillaSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color = Main.HalfModColor; 
        VanillaSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        VanillaSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        ModSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color = Main.HalfModColor;
        ModSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        ModSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        RoleSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color = Main.HalfModColor;
        RoleSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        RoleSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        ExtensionButton.inactiveSprites.GetComponent<SpriteRenderer>().color = Main.HalfModColor;
        ExtensionButton.activeSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        ExtensionButton.selectedSprites.GetComponent<SpriteRenderer>().color = Main.ThreeQuarterModColor;
        VanillaSettingsButton.activeTextColor = Color.white;
        VanillaSettingsButton.inactiveTextColor = Color.white;
        ModSettingsButton.activeTextColor = Color.white;
        ModSettingsButton.inactiveTextColor = Color.white;
        RoleSettingsButton.activeTextColor = Color.white;
        RoleSettingsButton.inactiveTextColor = Color.white;
        ExtensionButton.activeTextColor = Color.white;
        ExtensionButton.inactiveTextColor = Color.white;
        
        ModSettingsButton.GetComponentInChildren<TextMeshPro>().DestroyTranslator();
        VanillaSettingsButton.GetComponentInChildren<TextMeshPro>().DestroyTranslator();
        RoleSettingsButton.GetComponentInChildren<TextMeshPro>().DestroyTranslator();
        ExtensionButton.GetComponentInChildren<TextMeshPro>().DestroyTranslator();
        ModSettingsButton.GetComponentInChildren<TextMeshPro>().text = "Mod Settings";
        VanillaSettingsButton.GetComponentInChildren<TextMeshPro>().text = "Vanilla Settings";
        ExtensionButton.GetComponentInChildren<TextMeshPro>().text = "Extensions";
        ModSettingsButton.gameObject.SetActive(true);
        VanillaSettingsButton.gameObject.SetActive(true);
        RoleSettingsButton.gameObject.SetActive(true);
        ExtensionButton.gameObject.SetActive(true);
            
        __instance.ControllerSelectable.Add(VanillaSettingsButton);
        __instance.ControllerSelectable.Add(ModSettingsButton);
        __instance.ControllerSelectable.Add(RoleSettingsButton);
        __instance.ControllerSelectable.Add(ExtensionButton);
        
        ModSettingsTab = Object.Instantiate(__instance.GameSettingsTab, __instance.GameSettingsTab.transform.parent);
        VanillaSettingsTab = Object.Instantiate(__instance.GameSettingsTab, __instance.GameSettingsTab.transform.parent);
        RoleSettingsTab = Object.Instantiate(__instance.GameSettingsTab, __instance.GameSettingsTab.transform.parent);
        GameModeTab = Object.Instantiate(__instance.GameSettingsTab, __instance.GameSettingsTab.transform.parent);

        ModSettingsButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => ChangeCustomTab(ModSettingsTab, ModSettingsButton)));
        VanillaSettingsButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => ChangeCustomTab(VanillaSettingsTab, VanillaSettingsButton)));
        ExtensionButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => {Application.OpenURL("https://limeau.github.io/extensions.html");}));

        if (Main.GetActiveGameMode() == null) StartStandardOptions(__instance);
        else StartGameModeOptions(Main.GetActiveGameMode(), __instance);
        ChangeCustomTab(VanillaSettingsTab, VanillaSettingsButton);
    }
    
    public static void StartStandardOptions(GameSettingMenu __instance)
    {
        RoleSettingsButton.GetComponentInChildren<TextMeshPro>().text = "Role Settings";
        RoleSettingsButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => ChangeCustomTab(RoleSettingsTab, RoleSettingsButton)));
    }
    
    public static void StartGameModeOptions(GameMode gm, GameSettingMenu __instance)
    {
        RoleSettingsButton.GetComponentInChildren<TextMeshPro>().text = gm.Name;
        RoleSettingsButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => ChangeCustomTab(GameModeTab, RoleSettingsButton)));
    }

    public static void ChangeCustomTab(GameOptionsMenu menu, PassiveButton button)
    {
        if (AllButton != null) AllButton.gameObject.SetActive(false);
        ModSettingsTab.gameObject.SetActive(false);
        VanillaSettingsTab.gameObject.SetActive(false);
        RoleSettingsTab.gameObject.SetActive(false);
        GameModeTab.gameObject.SetActive(false);
        GameSettingMenu.Instance.RoleSettingsTab.gameObject.SetActive(false);
        
        ModSettingsButton.SelectButton(false);
        VanillaSettingsButton.SelectButton(false);
        RoleSettingsButton.SelectButton(false);

        button.SelectButton(true);
        
        menu.gameObject.SetActive(true);
        
        if (menu == ModSettingsTab) SetModSettingsTab(); 
        if (menu == RoleSettingsTab) SetRoleSettingsTab(); 
        if (menu == GameModeTab) SetGmTab(); 
    }

    public static MapSelectButton CrewmateButton;
    public static MapSelectButton ImpostorButton;
    public static MapSelectButton NeutralButton;
    public static MapSelectButton CovenButton;
    public static MapSelectButton ModifierButton;

    public static void SetGmTab()
    {
        foreach (var child in GameModeTab.Children)
        {
            child.gameObject.SetActive(false);
        }
        GameModeTab.MapPicker.gameObject.SetActive(false);
        
        foreach (var obj in Object.FindObjectsOfType<CategoryHeaderMasked>())
        {
            obj.gameObject.SetActive(false);
        }
        
        if (!GmSettingsInitialized)
        {
            GmSettingsInitialized = true;
            SetupGmTab();
        }
        
        foreach (var obj in GmObjects)
        {
            try
            {
                if (Main.GetActiveGameMode() == obj.Value) obj.Key.SetActive(true);
            }
            catch (Exception e)
            {
                Main.Logger.LogInfo(e);
            }
        }
    }
    
    public static void SetModSettingsTab()
    {
        foreach (var child in ModSettingsTab.Children)
        {
            child.gameObject.SetActive(false);
        }
        ModSettingsTab.MapPicker.gameObject.SetActive(false);
        
        foreach (var obj in Object.FindObjectsOfType<CategoryHeaderMasked>())
        {
            obj.gameObject.SetActive(false);
        }
        
        if (!ModSettingsInitialized)
        {
            ModSettingsInitialized = true;
            SetupModSettingsTab();
        }
        
        foreach (var obj in ModSettingObjects)
        {
            try
            {
                obj.SetActive(true);
            }
            catch (Exception e)
            {
                Main.Logger.LogInfo(e);
            }
        }
    }

    public static void SetRoleSettingsTab()
    { 
        foreach (var child in RoleSettingsTab.Children) 
        { 
            child.gameObject.SetActive(false);
        }

        RoleSettingsTab.MapPicker.gameObject.SetActive(true);
        RoleSettingsTab.MapPicker.Labeltext.DestroyTranslator();
        RoleSettingsTab.MapPicker.Labeltext.text = "Roles";


        if (!RoleSettingsInitialized)
        {

            // Crewmate Tab
            CrewmateButton = RoleSettingsTab.MapPicker.mapButtons[0];
            CrewmateButton.SetImage(Utils.LoadSprite("TOHO.Resources.Images.TabIcon_CrewmateRoles.png", 120f),
                CrewmateButton.GetComponentInChildren<SpriteRenderer>().material.GetInt(PlayerMaterial.MaskLayer));
            CrewmateButton.Button.OnClick.RemoveAllListeners();
            CrewmateButton.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => SwitchToCrewmateTab()));

            // Impostor Tab
            ImpostorButton = RoleSettingsTab.MapPicker.mapButtons[1];
            ImpostorButton.SetImage(Utils.LoadSprite("TOHO.Resources.Images.TabIcon_ImpostorRoles.png", 120f),
                ImpostorButton.GetComponentInChildren<SpriteRenderer>().material.GetInt(PlayerMaterial.MaskLayer));
            ImpostorButton.Button.OnClick.RemoveAllListeners();
            ImpostorButton.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => SwitchToImpostorTab()));

            // Neutral Tab
            NeutralButton = RoleSettingsTab.MapPicker.mapButtons[2];
            NeutralButton.SetImage(Utils.LoadSprite("TOHO.Resources.Images.TabIcon_NeutralRoles.png", 120f),
                NeutralButton.GetComponentInChildren<SpriteRenderer>().material.GetInt(PlayerMaterial.MaskLayer));
            NeutralButton.Button.OnClick.RemoveAllListeners();
            NeutralButton.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => SwitchToNeutralTab()));

            // Coven Tab
            CovenButton = RoleSettingsTab.MapPicker.mapButtons[3];
            CovenButton.SetImage(Utils.LoadSprite("TOHO.Resources.Images.TabIcon_CovenRoles.png", 120f),
                CovenButton.GetComponentInChildren<SpriteRenderer>().material.GetInt(PlayerMaterial.MaskLayer));
            CovenButton.Button.OnClick.RemoveAllListeners();
            CovenButton.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => SwitchToCovenTab()));

            // Modifier Tab
            ModifierButton = RoleSettingsTab.MapPicker.mapButtons[4];
            ModifierButton.SetImage(Utils.LoadSprite("TOHO.Resources.Images.TabIcon_Modifiers.png", 120f),
                ModifierButton.GetComponentInChildren<SpriteRenderer>().material.GetInt(PlayerMaterial.MaskLayer));
            ModifierButton.Button.OnClick.RemoveAllListeners();
            ModifierButton.Button.OnClick.AddListener((UnityEngine.Events.UnityAction)(() => SwitchToModifierTab()));
            
            SetupCrewmateTab();
            SetupImpostorTab();
            SetupNeutralTab();
            SetupModifierTab();
            SetupCovenTab();
            
            RoleSettingsInitialized = true;
        }

        new LateTask(() => { SwitchToCrewmateTab(); }, 0.01f);
        
        
        foreach (var obj in Object.FindObjectsOfType<CategoryHeaderMasked>())
        {
            obj.gameObject.SetActive(false);
        }
    }

    public static void SwitchToCrewmateTab()
    {
        RoleSettingsTab.MapPicker.MapImage.sprite = Utils.LoadSprite("TOHO.Resources.Images.CrewmateImage.png", 100f);
        RoleSettingsTab.MapPicker.MapName.sprite = Utils.LoadSprite("TOHO.Resources.Images.CrewmatesText.png", 50f);
        
        CrewmateButton.Button.SelectButton(true);
        ImpostorButton.Button.SelectButton(false);
        NeutralButton.Button.SelectButton(false);
        CovenButton.Button.SelectButton(false);
        ModifierButton.Button.SelectButton(false);
        
        var y = 0.9f;
        
        foreach (var obj in CrewmateObjects)
        {
            obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var obj in ImpostorObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in NeutralObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in CovenObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ModifierObjects)
        {
            obj.SetActive(false);
        }
        y += 0.6f;

        RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }
    public static void SwitchToImpostorTab()
    {
        var y = 0.9f;

        RoleSettingsTab.MapPicker.MapImage.sprite = Utils.LoadSprite("TOHO.Resources.Images.ImpostorImage.png", 100f);
        RoleSettingsTab.MapPicker.MapName.sprite = Utils.LoadSprite("TOHO.Resources.Images.ImpostorsText.png", 50f);
        
        CrewmateButton.Button.SelectButton(false);
        ImpostorButton.Button.SelectButton(true);
        NeutralButton.Button.SelectButton(false);
        CovenButton.Button.SelectButton(false);
        ModifierButton.Button.SelectButton(false);
        
        
        foreach (var obj in CrewmateObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ImpostorObjects)
        {
            obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var obj in NeutralObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in CovenObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ModifierObjects)
        {
            obj.SetActive(false);
        }
        y += 0.6f;

        RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }
    public static void SwitchToNeutralTab()
    {
        var y = 0.9f;

        RoleSettingsTab.MapPicker.MapImage.sprite = Utils.LoadSprite("TOHO.Resources.Images.NeutralImage.png", 100f);
        RoleSettingsTab.MapPicker.MapName.sprite = Utils.LoadSprite("TOHO.Resources.Images.NeutralsText.png", 50f);
        
        CrewmateButton.Button.SelectButton(false);
        ImpostorButton.Button.SelectButton(false);
        NeutralButton.Button.SelectButton(true);
        CovenButton.Button.SelectButton(false);
        ModifierButton.Button.SelectButton(false);
        
        foreach (var obj in CrewmateObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ImpostorObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in NeutralObjects)
        {
            obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var obj in CovenObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ModifierObjects)
        {
            obj.SetActive(false);
        }
        y += 0.6f;

        RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }
    public static void SwitchToCovenTab()
    {
        var y = 0.9f;
        
        RoleSettingsTab.MapPicker.MapImage.sprite = Utils.LoadSprite("TOHO.Resources.Images.CovenImage.png", 100f);
        RoleSettingsTab.MapPicker.MapName.sprite = Utils.LoadSprite("TOHO.Resources.Images.CovenText.png", 50f);
        
        CrewmateButton.Button.SelectButton(false);
        ImpostorButton.Button.SelectButton(false);
        NeutralButton.Button.SelectButton(false);
        CovenButton.Button.SelectButton(true);
        ModifierButton.Button.SelectButton(false);
        
        foreach (var obj in CrewmateObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ImpostorObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in NeutralObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in CovenObjects)
        {
            obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var obj in ModifierObjects)
        {
            obj.SetActive(false);
        }
        y += 0.6f;

        RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }
    public static void SwitchToModifierTab()
    {
        var y = 0.9f;
        
        RoleSettingsTab.MapPicker.MapImage.sprite = Utils.LoadSprite("TOHO.Resources.Images.ModifierImage.png", 100f);
        RoleSettingsTab.MapPicker.MapName.sprite = Utils.LoadSprite("TOHO.Resources.Images.ModifiersText.png", 50f);
        
        CrewmateButton.Button.SelectButton(false);
        ImpostorButton.Button.SelectButton(false);
        NeutralButton.Button.SelectButton(false);
        CovenButton.Button.SelectButton(false);
        ModifierButton.Button.SelectButton(true);

        foreach (var obj in CrewmateObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ImpostorObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in NeutralObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in CovenObjects)
        {
            obj.SetActive(false);
        }
        foreach (var obj in ModifierObjects)
        {
            obj.SetActive(true);
            y -= 0.6f;
        }
        y += 0.6f;
        
        RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }

    public static PassiveButton AllButton;
    public static void SwitchToAdvancedRoleSettings(CustomRoles role)
    {
        var menu = GameSettingMenu.Instance; 
        var advanced = menu.RoleSettingsTab; 
        advanced.gameObject.SetActive(true);
        RoleSettingsTab.gameObject.SetActive(false);
        advanced.AllButton.ReceiveClickDown();
        advanced.roleTabs[1].ReceiveClickDown();

        foreach (var obj in advanced.roleTabs)
        {
            obj.gameObject.SetActive(false);
        }

        foreach (var obj in advanced.advancedSettingChildren)
        {
            obj.gameObject.SetActive(false);
        }

        AllButton = Object.Instantiate(advanced.AllButton, advanced.AllButton.transform.parent);
        AllButton.OnClick.RemoveAllListeners();
        AllButton.OnClick.AddListener((UnityAction)(() =>
        {
            AllButton.gameObject.SetActive(false);
            ChangeCustomTab(RoleSettingsTab, RoleSettingsButton);
            switch (role.GetCustomRoleTeamFromRole())
            {
                case Custom_Team.Crewmate:
                    new LateTask(() =>
                    {
                        SwitchToCrewmateTab();
                    }, 0.02f);                   
                    break;
                case Custom_Team.Impostor:
                    new LateTask(() =>
                    {
                        SwitchToImpostorTab();
                    }, 0.02f); 
                    break;
                case Custom_Team.Neutral:
                    new LateTask(() =>
                    {
                        SwitchToNeutralTab();
                    }, 0.02f); 
                    break;
                case Custom_Team.Coven:
                    new LateTask(() =>
                    {
                        SwitchToCovenTab();
                    }, 0.02f); 
                    break;
                case Custom_Team.Unknown:
                    new LateTask(() =>
                    {
                        SwitchToModifierTab();
                    }, 0.02f); 
                    break;
            }
        }));
        AllButton.gameObject.SetActive(true);
        
        advanced.roleHeaderText.text = role.RoleName;
        if (role.ScreenshotPath.Any()) advanced.roleScreenshot.sprite = Utils.LoadSprite(role.ScreenshotPath.RandomElement(), 500f);
        else advanced.roleScreenshot.sprite = Utils.LoadSprite("", 500f);
        advanced.roleDescriptionText.text = role.LongDescription;
        ColorUtility.TryParseHtmlString(role.RoleColor, out var c);
        advanced.roleHeaderText.color = c;
        _ = ColorUtility.TryParseHtmlString("#000000", out var c2);
        advanced.roleHeaderSprite.color = Color.Lerp(c, c2, 0.5f);

        foreach (var oldrole in Main.AllRoles.Values.Where(x => x != role))
        {
            if (oldrole.IsOptionIninialized) oldrole.StopAdvancedOptions();
        }
        
        if (!role.IsOptionIninialized)
        {
            role.SetupAdvancedOptions(-1.5f);
            role.IsOptionIninialized = true;
        }

        role.StartAdvancedOptions(-1.5f);
    }

    public static List<CategoryHeaderMasked> Headers = [];

    public static void SetupGmTab()
    {
        foreach (var gm in Main.InstalledGameModes)
        {
            var y = 1.9f;
            OptionManager.SetupGmHeader(y, gm, RoleSettingsTab);
            foreach (var kvp in BoolGmSettings.Where(x => x.Value == gm))
            {
                var option = kvp.Key;
                y -= 0.6f;
                option.SetupBooleanOption(y: y);
            }        
            foreach (var kvp in NumberGmSettings.Where(x => x.Value == gm))
            {
                var option = kvp.Key;
                y -= 0.6f;
                option.SetupNumberOption(y: y);
            }
            foreach (var kvp in StringGmSettings.Where(x => x.Value == gm))
            {
                var option = kvp.Key;
                y -= 0.6f;
                option.SetupStringOption(y: y);
            }
            y -= 0.6f;
            RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
            RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
        }
    }
    
    public static void SetupModSettingsTab()
    {
        var y = 1.9f;
        
        Headers.Add(OptionManager.SetupHeader(y, "Mod Theme", ModSettingObjects, ModSettingsTab, Main.CustomizeableModColor));
        foreach (var option in BoolModSettings.Where(x => x.OptionTab == OptionTabs.ModTheme))
        {
            y -= 0.6f;
            option.SetupBooleanOption(y: y);
        }        
        foreach (var option in NumberModSettings.Where(x => x.OptionTab == OptionTabs.ModTheme))
        {
            y -= 0.6f;
            option.SetupNumberOption(y: y);
        }
        foreach (var option in StringModSettings.Where(x => x.OptionTab == OptionTabs.ModTheme))
        {
            y -= 0.6f;
            option.SetupStringOption(y: y);
        }
        y -= 0.6f;

        Headers.Add(OptionManager.SetupHeader(y, "Game Mode Selection", ModSettingObjects, ModSettingsTab, Main.CustomizeableModColor));
        foreach (var option in BoolModSettings.Where(x => x.OptionTab == OptionTabs.GameMode))
        {
            y -= 0.6f;
            option.SetupBooleanOption(y: y);
        }        
        foreach (var option in NumberModSettings.Where(x => x.OptionTab == OptionTabs.GameMode))
        {
            y -= 0.6f;
            option.SetupNumberOption(y: y);
        }
        foreach (var option in StringModSettings.Where(x => x.OptionTab == OptionTabs.GameMode))
        {
            y -= 0.6f;
            option.SetupStringOption(y: y);
        }

        y -= 0.6f;
        Headers.Add(OptionManager.SetupHeader(y, "Ejection Settings", ModSettingObjects, ModSettingsTab, Main.CustomizeableModColor));

        foreach (var option in BoolModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsEjection))
        {
            y -= 0.6f;
            option.SetupBooleanOption(y: y);
        }        
        foreach (var option in NumberModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsEjection))
        {
            y -= 0.6f;
            option.SetupNumberOption(y: y);
        }
        foreach (var option in StringModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsEjection))
        {
            y -= 0.6f;
            option.SetupStringOption(y: y);
        }

        y -= 0.6f;
        Headers.Add(OptionManager.SetupHeader(y, "Game Settings", ModSettingObjects, ModSettingsTab, Main.CustomizeableModColor));

        foreach (var option in BoolModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsGame))
        {
            y -= 0.6f;
            option.SetupBooleanOption(y: y);
        }        
        foreach (var option in NumberModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsGame))
        {
            y -= 0.6f;
            option.SetupNumberOption(y: y);
        }
        foreach (var option in StringModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsGame))
        {
            y -= 0.6f;
            option.SetupStringOption(y: y);
        }
        
        y -= 0.6f;
        Headers.Add(OptionManager.SetupHeader(y, "Lobby Settings", ModSettingObjects, ModSettingsTab, Main.CustomizeableModColor));

        foreach (var option in BoolModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsLobby))
        {
            y -= 0.6f;
            option.SetupBooleanOption(y: y);
        }        
        foreach (var option in NumberModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsLobby))
        {
            y -= 0.6f;
            option.SetupNumberOption(y: y);
        }
        foreach (var option in StringModSettings.Where(x => x.OptionTab == OptionTabs.ModSettingsLobby))
        {
            y -= 0.6f;
            option.SetupStringOption(y: y);
        }
        ModSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        ModSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }

    public static void SetupCrewmateTab()
    {
        var y = 0.9f;

        OptionManager.SetupHeader(y, "Crewmate Vanilla", CrewmateObjects, RoleSettingsTab, Color.cyan);
        
        foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateVanilla))
        {
            y -= 0.6f;
            option.SetupRoleOption(CrewmateObjects, y);
        }
        y -= 0.6f;
        OptionManager.SetupHeader(y, "Crewmate Vanilla Ghost", CrewmateObjects, RoleSettingsTab, Color.cyan);
        
        foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateVanillaGhost))
        {
            y -= 0.6f;
            option.SetupRoleOption(CrewmateObjects, y);
        }

        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmateHindering))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Hindering", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateHindering))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmateInvestigative))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Investigative", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateInvestigative))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmateKilling))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Killing", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateKilling))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmatePower))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Power", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmatePower))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmateSupport))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Support", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateSupport))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
        
        if (CrewmateSettings.Any(x => x.OptionTab == RoleCategories.CrewmateGhosts))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Crewmate Ghosts", CrewmateObjects, RoleSettingsTab, Color.cyan);
            foreach (var option in CrewmateSettings.Where(x => x.OptionTab == RoleCategories.CrewmateGhosts))
            {
                y -= 0.6f;
                option.SetupRoleOption(CrewmateObjects, y);
            }
        }
    }

    public static void SetupImpostorTab()
    {
        var y = 0.9f;
        
        OptionManager.SetupHeader(y, "Impostor Vanilla", ImpostorObjects, RoleSettingsTab, Color.red);
        
        foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorVanilla))
        {
            y -= 0.6f;
            option.SetupRoleOption(ImpostorObjects, y);
        }
        y -= 0.6f;
        OptionManager.SetupHeader(y, "Impostor Vanilla Ghosts", ImpostorObjects, RoleSettingsTab, Color.red);
        
        foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorVanillaGhosts))
        {
            y -= 0.6f;
            option.SetupRoleOption(ImpostorObjects, y);
        }
        
        if (ImpostorSettings.Any(x => x.OptionTab == RoleCategories.ImpostorConcealing))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Impostor Concealing", ImpostorObjects, RoleSettingsTab, Color.red);
            foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorConcealing))
            {
                y -= 0.6f;
                option.SetupRoleOption(ImpostorObjects, y);
            }
        }
        if (ImpostorSettings.Any(x => x.OptionTab == RoleCategories.ImpostorHindering))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Impostor Hindering", ImpostorObjects, RoleSettingsTab, Color.red);
            foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorHindering))
            {
                y -= 0.6f;
                option.SetupRoleOption(ImpostorObjects, y);
            }
        }
        if (ImpostorSettings.Any(x => x.OptionTab == RoleCategories.ImpostorKilling))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Impostor Killing", ImpostorObjects, RoleSettingsTab, Color.red);
            foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorKilling))
            {
                y -= 0.6f;
                option.SetupRoleOption(ImpostorObjects, y);
            }
        }
        if (ImpostorSettings.Any(x => x.OptionTab == RoleCategories.ImpostorSupport))
        {                   
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Impostor Support", ImpostorObjects, RoleSettingsTab, Color.red);
            foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorSupport))
            {
                y -= 0.6f;
                option.SetupRoleOption(ImpostorObjects, y);
            }
        }
        if (ImpostorSettings.Any(x => x.OptionTab == RoleCategories.ImpostorGhosts))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Impostor Ghosts", ImpostorObjects, RoleSettingsTab, Color.red);
            foreach (var option in ImpostorSettings.Where(x => x.OptionTab == RoleCategories.ImpostorGhosts))
            {
                y -= 0.6f;
                option.SetupRoleOption(ImpostorObjects, y);
            }
        }
    }
    public static void SetupNeutralTab()
    {
        var y = 1.5f;
        
        if (NeutralSettings.Any(x => x.OptionTab == RoleCategories.NeutralBenign))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Neutral Benign", NeutralObjects, RoleSettingsTab, Color.gray);
            foreach (var option in NeutralSettings.Where(x => x.OptionTab == RoleCategories.NeutralBenign))
            {
                y -= 0.6f;
                option.SetupRoleOption(NeutralObjects, y);
            }
        }
        if (NeutralSettings.Any(x => x.OptionTab == RoleCategories.NeutralIndependent))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Neutral Chaos", NeutralObjects, RoleSettingsTab, Color.gray);
            foreach (var option in NeutralSettings.Where(x => x.OptionTab == RoleCategories.NeutralIndependent))
            {
                y -= 0.6f;
                option.SetupRoleOption(NeutralObjects, y);
            }
        }
        if (NeutralSettings.Any(x => x.OptionTab == RoleCategories.NeutralKilling))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Neutral Killing", NeutralObjects, RoleSettingsTab, Color.gray);
            foreach (var option in NeutralSettings.Where(x => x.OptionTab == RoleCategories.NeutralKilling))
            {
                y -= 0.6f;
                option.SetupRoleOption(NeutralObjects, y);
            }
        }
        if (NeutralSettings.Any(x => x.OptionTab == RoleCategories.NeutralGhosts))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Neutral Ghosts", NeutralObjects, RoleSettingsTab, Color.gray);
            foreach (var option in NeutralSettings.Where(x => x.OptionTab == RoleCategories.NeutralGhosts))
            {
                y -= 0.6f;
                option.SetupRoleOption(NeutralObjects, y);
            }
        }
    }
    public static void SetupCovenTab()
    {
        var y = 1.5f;

        if (CovenSettings.Any(x => x.OptionTab == RoleCategories.CovenKilling))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Coven Killing", CovenObjects, RoleSettingsTab, Color.magenta);
            foreach (var option in CovenSettings.Where(x => x.OptionTab == RoleCategories.CovenKilling))
            {
                y -= 0.6f;
                option.SetupRoleOption(CovenObjects, y);
            }
        }   

        if (CovenSettings.Any(x => x.OptionTab == RoleCategories.CovenPower))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Coven Power", CovenObjects, RoleSettingsTab, Color.magenta);
            foreach (var option in CovenSettings.Where(x => x.OptionTab == RoleCategories.CovenPower))
            {
                y -= 0.6f;
                option.SetupRoleOption(CovenObjects, y);
            }
        }   

        if (CovenSettings.Any(x => x.OptionTab == RoleCategories.CovenTrickery))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Coven Trickery", CovenObjects, RoleSettingsTab, Color.magenta);
            foreach (var option in CovenSettings.Where(x => x.OptionTab == RoleCategories.CovenTrickery))
            {
                y -= 0.6f;
                option.SetupRoleOption(CovenObjects, y);
            }
        }   

        if (CovenSettings.Any(x => x.OptionTab == RoleCategories.CovenUtility))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Coven Utility", CovenObjects, RoleSettingsTab, Color.magenta);
            foreach (var option in CovenSettings.Where(x => x.OptionTab == RoleCategories.CovenUtility))
            {
                y -= 0.6f;
                option.SetupRoleOption(CovenObjects, y);
            }
        }
        if (CovenSettings.Any(x => x.OptionTab == RoleCategories.CovenGhosts))
        {       
            y -= 0.6f;
            OptionManager.SetupHeader(y, "Coven Ghosts", CovenObjects, RoleSettingsTab, Color.magenta);
            foreach (var option in CovenSettings.Where(x => x.OptionTab == RoleCategories.CovenGhosts))
            {
                y -= 0.6f;
                option.SetupRoleOption(CovenObjects, y);
            }
        }    
    }
    public static void SetupModifierTab()
    {
        var y = 0.9f;
        
        OptionManager.SetupHeader(y, "Modifiers", ModifierObjects, RoleSettingsTab, Color.yellow);
        foreach (var option in ModifierSettings.Where(x => x.OptionTab == RoleCategories.Modifier))
        {
            y -= 0.6f;
            option.SetupRoleOption(ModifierObjects, y);
        }
    }
}
public enum OptionTabs
{
    ModTheme,
    GameMode,
    ModSettingsEjection,
    ModSettingsGame,
    ModSettingsLobby,
    RoleSetting,
    GameModeSetting
}
public enum RoleCategories
{
    CrewmateVanilla,
    CrewmateVanillaGhost,
    CrewmateHindering,
    CrewmateInvestigative,
    CrewmateSupport,
    CrewmateKilling,
    CrewmatePower,
    CrewmateGhosts,
    
    ImpostorVanilla,
    ImpostorVanillaGhosts,
    ImpostorKilling,
    ImpostorSupport,
    ImpostorConcealing,
    ImpostorHindering,
    ImpostorGhosts,
    
    NeutralBenign,
    NeutralIndependent,
    NeutralKilling,
    NeutralGhosts,
    
    CovenPower,
    CovenKilling,
    CovenTrickery,
    CovenUtility,
    CovenGhosts,
    
    Modifier,
    
    GameModeRole
}