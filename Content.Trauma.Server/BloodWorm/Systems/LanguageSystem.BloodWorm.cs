// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Common.Language;
using Robust.Shared.Prototypes;

namespace Content.Trauma.Server.Language;

public sealed partial class LanguageSystem
{
    private static readonly ProtoId<LanguagePrototype> BloodWormLanguage = "BloodWorm";

    public override string ObfuscateSpeech(string message, LanguagePrototype language, EntityUid messageSource)
    {
        return language.ID == BloodWormLanguage.Id
            ? base.ObfuscateSpeech(message, language)
            : base.ObfuscateSpeech(message, language, messageSource);
    }
}
