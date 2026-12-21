using Newtonsoft.Json;
using PeterHan.PLib.Options;

namespace Baiye.FusionPower
{
    [JsonObject(MemberSerialization.OptIn), RestartRequired]
    public sealed class PlantOptions
    {
        [JsonProperty, Option("STRINGS.BAIYEFUSION.COMPACT","STRINGS.BAIYEFUSION.DEFAULTS")] public bool Compact {get;set;}
        [JsonProperty, Option("STRINGS.BAIYEFUSION.QUIET","STRINGS.BAIYEFUSION.DEFAULTS")] public bool Quiet {get;set;}
        [JsonProperty, Option("STRINGS.BAIYEFUSION.HIDE","STRINGS.BAIYEFUSION.DEFAULTS")] public bool HideMarks {get;set;}
        [JsonProperty, Option("STRINGS.BAIYEFUSION.DROP","STRINGS.BAIYEFUSION.DEFAULTS")] public bool DropCarbon {get;set;}
        [JsonProperty, Option("STRINGS.BAIYEFUSION.DEBUG","STRINGS.BAIYEFUSION.DEBUG")] public bool Diagnostics {get;set;}
        internal static PlantOptions Current=new PlantOptions();
        internal static void Register(FusionMod mod)
        {
            bool zh=FusionStrings.UseChinese();
            Strings.Add("STRINGS.BAIYEFUSION.COMPACT",zh?"默认折叠运行详情":"Collapse details");
            Strings.Add("STRINGS.BAIYEFUSION.QUIET",zh?"减少动态效果":"Reduce motion");
            Strings.Add("STRINGS.BAIYEFUSION.HIDE",zh?"隐藏辅助标记":"Hide marks");
            Strings.Add("STRINGS.BAIYEFUSION.DROP",zh?"默认精炼碳落地":"Drop carbon by default");
            Strings.Add("STRINGS.BAIYEFUSION.DEBUG",zh?"记录详细运行日志":"Detailed diagnostics");
            Strings.Add("STRINGS.BAIYEFUSION.DEFAULTS",zh?"新建筑的初始设置。已有建筑请在侧栏单独调整。":"Defaults for new buildings. Existing units use their own settings.");
            PeterHan.PLib.Core.PUtil.InitLibrary();
            new POptions().RegisterOptions(mod,typeof(PlantOptions));
            Current=POptions.ReadSettings<PlantOptions>()??new PlantOptions();
        }
    }
}
