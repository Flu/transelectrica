using System.Xml.Serialization;

using HarmonyLib;
using KSA;

namespace Transelectrica;

internal class Hooks
{
    public static void Apply(Harmony harmony)
    {
        Postfix(harmony, AccessTools.Method(typeof(XmlHelper), nameof(XmlHelper.BuildAttributeOverrides)), nameof(AddXmlElement));
        Postfix(harmony, AccessTools.Method(typeof(ModuleList), nameof(ModuleList.CreateModules)), nameof(CreateModules));
        // VehicleUpdateState.UpdateModules is AggressiveInlining (a patch there may never run); the stock
        // PowerConsumer pass it calls is not, so PartyLight runs right after the stock consumers.
        Postfix(harmony, AccessTools.Method(typeof(PowerConsumer), nameof(PowerConsumer.UpdateModules)), nameof(UpdateModules));
        //Postfix(harmony, AccessTools.Method(typeof(PartTree), nameof(PartTree.UpdateRenderData)), nameof(UpdateRenderData));
        Postfix(harmony, AccessTools.Method(typeof(Part), nameof(Part.ShowContextMenu)), nameof(DrawStateInfo));
        Postfix(harmony, AccessTools.Method(typeof(Part), nameof(Part.DrawPartInfo)), nameof(DrawPartInfo));
    }

    private static void Postfix(Harmony harmony, System.Reflection.MethodInfo? target, string patch) =>
        harmony.Patch(target ?? throw new MissingMethodException(patch), postfix: new HarmonyMethod(typeof(Hooks), patch));

    // XmlHelper only scans KSA.dll for TemplateDataBase types: teach <Components> the <PartyLight> element.
    private static void AddXmlElement(XmlAttributeOverrides __result) {
        __result[typeof(PartTemplate), "Components"]!.XmlArrayItems.Add(
            new XmlArrayItemAttribute("RadioIsotopeThermalGenerator", typeof(Rtg.Template)));
        
        __result[typeof(PartInstance), "Components"]!.XmlElements.Add(
            new XmlElementAttribute("RadioIsotopeThermalGeneratorData", typeof(Rtg.SaveData)));
    }

    // ModuleList.CreateModules calls each stock module's CreateComponents by name.
    private static void CreateModules(Part part, PartTemplate template) => Rtg.CreateComponents(part, template);

    // VehicleUpdateState.UpdateModules calls each stock module's UpdateModules by name.
    private static void UpdateModules(ref ModuleUpdateContext context) => Rtg.UpdateModules(in context);

    private static void DrawStateInfo(Part __instance) {
        Span<Rtg> span21 = __instance.SubtreeModules.Get<Rtg>();
        for (int i = 0; i < span21.Length; i++)
        {
            Rtg powerConsumer = span21[i];
            powerConsumer.DrawStateInfo();
        }
    }

    private static void DrawPartInfo(Part __instance)
    {
        Span<char> buf = stackalloc char[128];
        Span<Rtg> span = __instance.SubtreeModules.Get<Rtg>();
        for (int i = 0; i < span.Length; i++)
        {
            Rtg current = span[i];
            current.DrawPartInfo(buf);
        }
    }
}