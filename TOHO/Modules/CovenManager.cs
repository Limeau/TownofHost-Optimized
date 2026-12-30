using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;

namespace TOHO;

public static class CovenManager
{
    public static byte NecronomiconHolder = byte.MaxValue;
    public static CustomRoles Necronomicon = new CustomRoles("Limeau.Necronomicon", "乂", "Necronomicon", "This role represents the Necronomicon, which gives the Coven roles more power.", "#9933ff", RoleTypes.Crewmate, RoleCategories.Modifier, isHidden: true);
}