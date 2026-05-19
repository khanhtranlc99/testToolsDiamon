using UnityEngine;

public static class ColorPalette
{
    public const string BlueDark = "222292";
    public const string Purple = "6426C6";
    public const string Blue = "3770DA";
    public const string RedDark = "602127";
    public const string Indigo = "4343BC";
    public const string Brown = "7C411E";

    public const string Ivory = "D1D0BB";
    public const string Pink = "D44B84";
    public const string Green = "86B43A";
    public const string PinkLight = "D77B8A";
    public const string BlackGray = "363636";
    public const string Beige = "E2B68B";

    public const string Red = "CB3726";
    public const string GreenDark = "41882B";
    public const string Gray = "6D6D6D";
    public const string Cyan = "56BBC0";
    public const string Yellow = "E7C344";
    public const string Orange = "E17030";
}

public static class ColorPalette32
{
    public static readonly Color32 BlueDark = new Color32(0x22, 0x22, 0x92, 255);
    public static readonly Color32 Purple = new Color32(0x64, 0x26, 0xC6, 255);
    public static readonly Color32 Blue = new Color32(0x37, 0x70, 0xDA, 255);
    public static readonly Color32 RedDark = new Color32(0x60, 0x21, 0x27, 255);
    public static readonly Color32 Indigo = new Color32(0x43, 0x43, 0xBC, 255);
    public static readonly Color32 Brown = new Color32(0x7C, 0x41, 0x1E, 255);

    public static readonly Color32 Ivory = new Color32(0xD1, 0xD0, 0xBB, 255);
    public static readonly Color32 Pink = new Color32(0xD4, 0x4B, 0x84, 255);
    public static readonly Color32 Green = new Color32(0x86, 0xB4, 0x3A, 255);
    public static readonly Color32 PinkLight = new Color32(0xD7, 0x7B, 0x8A, 255);
    public static readonly Color32 BlackGray = new Color32(0x36, 0x36, 0x36, 255);
    public static readonly Color32 Beige = new Color32(0xE2, 0xB6, 0x8B, 255);

    public static readonly Color32 Red = new Color32(0xCB, 0x37, 0x26, 255);
    public static readonly Color32 GreenDark = new Color32(0x41, 0x88, 0x2B, 255);
    public static readonly Color32 Gray = new Color32(0x6D, 0x6D, 0x6D, 255);
    public static readonly Color32 Cyan = new Color32(0x56, 0xBB, 0xC0, 255);
    public static readonly Color32 Yellow = new Color32(0xE7, 0xC3, 0x44, 255);
    public static readonly Color32 Orange = new Color32(0xE1, 0x70, 0x30, 255);
}

public enum ColorId
{
    BlueDark,
    Purple,
    Blue,
    RedDark,
    Indigo,
    Brown,
    Ivory,
    Pink,
    Green,
    PinkLight,
    BlackGray,
    Beige,
    Red,
    GreenDark,
    Gray,
    Cyan,
    Yellow,
    Orange
}