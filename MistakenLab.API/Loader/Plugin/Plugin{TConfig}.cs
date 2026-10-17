using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MistakenLab.API.Loader.Plugin;

public abstract class Plugin<TConfig> : Plugin where TConfig : class, new()
{
    public TConfig Config { get; set; } = new();

    public virtual string ConfigName => $"{Name}.yml";

    internal void LoadConfig()
    {
        ConfigLoader.LoadConfig(this);
    }
}
