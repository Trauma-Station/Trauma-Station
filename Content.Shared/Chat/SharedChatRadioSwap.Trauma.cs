// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Shared.Chat;

public abstract partial class SharedChatSystem
{
    /// <summary>
    /// Swaps what the player type so ; is default and ":h" Common. I have no idea if this is better or worse than touching upstream
    /// </summary>
    private static void SwapRadioPrefixes(ref string input)
    {
        if (input.StartsWith(RadioCommonPrefix))
        {
            input = $"{RadioChannelPrefix}{DefaultChannelKey} {input[1..].TrimStart()}";
        }
        else if (input.Length >= 2
                 && (input[0] == RadioChannelPrefix || input[0] == RadioChannelAltPrefix)
                 && char.ToLower(input[1]) == DefaultChannelKey)
        {
            input = $"{RadioCommonPrefix}{input[2..].TrimStart()}";
        }
    }
}
