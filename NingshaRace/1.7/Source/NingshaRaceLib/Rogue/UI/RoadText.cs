using Verse;

namespace NingshaRaceLib.Rogue;

//未翻译的词条保留可追踪的键名。
internal static class RoadText
{
    //语言切换后由原版翻译缓存提供当前文本。
    internal static string Get(string key)
    {
        if (key.TryTranslate(out var text) && !text.NullOrEmpty()) return text.ToString();
        if (Prefs.DevMode) Log.WarningOnce("[往昔之路] 缺少文本 " + key, GenText.StableStringHash(key));
        return key;
    }
}
