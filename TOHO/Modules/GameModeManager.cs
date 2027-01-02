using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class GameMode
{
    public string Name;
    public string Description;
    public string Instructions;
    public List<BooleanOptionItem> BoolOptions = [];
    public List<NumberOptionItem> NumberOptions = [];
    public List<StringOptionItem> StringOptions = [];
    public UnityAction RoleAssign;
    public Func<bool> GameEndPredicate;
    public Color32 Color;
    public GameMode(string name, string shortDescription, string instructions, List<BooleanOptionItem> boolOptions, List<NumberOptionItem> numberOptions, List<StringOptionItem> stringOptions, UnityAction roleAssign, Func<bool> gameEndPredicate, Color32 color)
    {
        BoolOptions = boolOptions;
        NumberOptions = numberOptions;
        StringOptions = stringOptions;
        Name = name;
        Description = shortDescription;
        Instructions = instructions;
        RoleAssign = roleAssign;
        GameEndPredicate = gameEndPredicate;
        Color = color;
    }
}