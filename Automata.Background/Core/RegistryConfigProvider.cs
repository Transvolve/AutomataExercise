using System;
using Microsoft.Win32;

namespace Automata.Background.Core
{
    public class RegistryConfigProvider : IConfigProvider
    {
        private const string RegistryPath = @"Software\Automata\App1";
        private const string ValueKey = "ConfiguredValue";

        public int GetConfiguredValue()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(ValueKey);
                        if (val != null && val is int)
                        {
                            return (int)val;
                        }
                    }
                }
            }
            catch { }
            return 0;
        }
    }
}
