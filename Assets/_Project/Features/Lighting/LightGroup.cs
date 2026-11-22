using System;

[Flags]
public enum LightGroup
{
    Street = 1 << 0,
    Car = 1 << 1
}
