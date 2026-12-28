using System;
using System.Collections.Generic;
using TMPro;
using TOHO;
using UnityEngine;
using Object = UnityEngine.Object;

public class NumberOptionItem
{
    private static readonly Dictionary<ToggleOption, NumberOptionItem> OptionMap = new();

    public OptionTabs OptionTab;
    public string OptionName;

    public string Id;
    
    public GameObject obj;
    public NumberOption Number;
    public Action<object> OnValueChanged;

    public float Value;
    public float DefaultValue;
    public float MinValue;
    public float MaxValue;
    public float Step;
    
    public NumberOptionSuffixes OptionSuffix;
    
    public NumberOptionItem(string id, string name, OptionTabs tab, float defaultValue, float minValue, float maxValue, float step, Action<object> onValueChanged = null, NumberOptionSuffixes suffix = NumberOptionSuffixes.Flat)
    {
        Id = id;
        OptionName = name;
        OptionTab = tab;
        Value = defaultValue;
        DefaultValue = defaultValue;
        MinValue = minValue;
        MaxValue = maxValue;
        OnValueChanged = onValueChanged;
        Step = step;
        
        OptionSuffix = suffix;
        
        this.SetInitialNumberValue();
    }

    public void SetValue(float value)
    {
        if (Equals(Value, value))
            return;

        Value = value;
        OnValueChanged?.Invoke(Value);
        OptionSaver.NumberValues[Id] = value;
        OptionSaver.Save();
    }

    public float GetValue(string key)
    {
        if (OptionSaver.NumberValues.ContainsKey(Id))
        {
            return OptionSaver.NumberValues[Id];
        }
        else return 0;
    }
}

public enum NumberOptionSuffixes
{
    Flat,
    Percent,
    Multiplier,
    Seconds
}