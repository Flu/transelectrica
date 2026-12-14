using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Xml.Serialization;
using Brutal.ImGuiApi;
using Brutal.Numerics;
using Core;

using KSA;

namespace Transelectrica;

public class Rtg : ModuleStateful<Rtg, RtgState, EmptyStruct, EmptyStruct>, IFlowManagerHost
{
    [XmlType(TypeName = "RadioIsotopeThermalGenerator")]
    public class Template : TemplateDataBase
    {
        [XmlElement]
        public MassReference ActiveMass = new MassReference(0.0f);

        [XmlElement]
        public FloatReference Efficiency = new FloatReference(0.0f);

        [XmlElement]
        public bool Depleted = false;

        public override void OnDataLoad(Mod mod)
        {
            ActiveMass.OnDataLoad(mod);
        }
    }

    [XmlType(TypeName = "RadioIsotopeThermalGeneratorData")]
    public class SaveData : SaveDataBase
    {
        [XmlElement("ActiveMass")]
        public MassReference ActiveMass = new MassReference(0.0f);

        [XmlElement("Efficiency")]
        public FloatReference Efficiency = new FloatReference(0.0f);

        [XmlElement("Depleted")]
        public bool Depleted = false;

        public override void OnDataLoad(Mod mod)
        {
            ActiveMass.OnDataLoad(mod);
        }
    }

    public required Watts Produced;
    public required MassReference MassAtBom;
    public required MassReference ActiveMass;
    public required double Efficiency;
    public required bool Depleted;

    // Values for PuO2
    public const double CHARACTERISTIC_HEAT_OUTPUT = 570f; // W/kg
    public const double FUEL_HALFLIFE = 87.74*365*24*3600; // seconds
    public const double EFFICIENCY_HALFLIFE = 76.0*365*24*3600; // seconds

    private PowerManager _powerManager;

    public required PowerManager PowerManager
    {
        get
        {
            Parent.FullPart.Tree!.ApplyTankAssignments();
            return _powerManager;
        }
        set
        {
            _powerManager = value;
        }
    }

    public void RecreateManager(PartTree tree)
    {
        bool showFlow = _powerManager.ShowFlow;
        _powerManager.Dispose();
        _powerManager = new PowerManager(Parent);
        _powerManager.ShowFlow = showFlow;
    }

    public void OnDrawUi(IViewport inViewport, ref readonly double4x4 matrixVehicleAsmb2Ego)
    {
        PowerManager.OnDrawUi(inViewport, in matrixVehicleAsmb2Ego);
    }

    protected Rtg(string templateId)
        : base(templateId)
    {
    }

    public static void CreateComponents(Part part, PartTemplate template)
    {
        foreach (TemplateDataBase component in template.Components)
        {
            if (component is Template template2)
            {
                Rtg generator = new Rtg(template2.Key)
                {
                    Parent = part,
                    Produced = Watts.Zero,
                    MassAtBom = template2.ActiveMass,
                    ActiveMass = template2.ActiveMass,
                    Efficiency = template2.Efficiency,
                    Depleted = template2.Depleted,
                    PowerManager = new PowerManager(part)
                };
                
                part.Modules.Add(generator);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override void CreateStates(out RtgState state, out EmptyStruct fxState)
    {
        state = new RtgState
        {
            Mass = ActiveMass,
            Efficiency = Efficiency,
            Depleted = Depleted,
        };
        fxState = default;
    }

    public override void Dispose()
    {
        PowerManager?.Dispose();
    }

    public static double CalculateNuclearMassLeft(double initialMass, double deltaT)
    {
        return initialMass*Math.Pow(0.5, deltaT/FUEL_HALFLIFE);
    }

    public static double CalculateEfficiencyLeft(double initialEfficiency, double deltaT)
    {
        return initialEfficiency*Math.Pow(0.5, deltaT/EFFICIENCY_HALFLIFE);
    }

    public static Watts CalculateElectricalOutput(double mass, double efficiency)
    {
        return new(Convert.ToSingle(mass*CHARACTERISTIC_HEAT_OUTPUT*efficiency));
    }

    public static Watts CalculateElectricalOutput(ref StateUpdater.ModuleAndNewStateRef state, double deltaT)
    {
        double mass = CalculateNuclearMassLeft(state.Module.ActiveMass, deltaT);
        double efficiency = CalculateEfficiencyLeft(state.Module.Efficiency, deltaT);

        state.Module.ActiveMass = new(mass);
        state.Module.Efficiency = efficiency;

        state.State.Mass = mass;
        state.State.Efficiency = efficiency;
        
        Watts wattsProducedInDt = CalculateElectricalOutput(mass, efficiency);
        state.Module.Produced = wattsProducedInDt;

        return wattsProducedInDt;
    }

    public static void UpdateModules(ref readonly ModuleUpdateContext context)
    {
        if (!context.Updaters.TryGetOrCreateTypeStateUpdater(out StateUpdater typeUpdater) || !ModuleStateful<Battery, BatteryState, EmptyStruct, EmptyStruct>.TryGetOrCreateFrom(context.Updaters, out ModuleStateful<Battery, BatteryState, EmptyStruct, EmptyStruct>.StateUpdater batteryUpdater))
        {
            return;
        }

        StateUpdater.ModuleAndNewStateEnumerator enumerator = typeUpdater.GetModulesAndNewStates().GetEnumerator();
        while (enumerator.MoveNext())
        {
            StateUpdater.ModuleAndNewStateRef current = enumerator.Current;

            if (current.State.Depleted == false)
            {
                Watts produced = CalculateElectricalOutput(ref current, context.Step.DeltaTime);
                Joules joulesChange = produced.Integrate(context.Step.DeltaTime);
                current.Module.PowerManager.Produce(batteryUpdater.GetNewStates(), joulesChange, out var _);

                if (produced.Value() <= 10f || Single.IsNaN(produced.Value()))
                {
                    current.Module.Depleted = true;
                    current.State.Depleted = true;

                    current.Module.Produced = Watts.Zero;
                }
            }
        }
    }

    public void DrawStateInfo()
    {
        Span<char> buffer = stackalloc char[128];
        ImGuiHelper.DrawTextWidget("Generator depleted:"u8, Depleted ? "Yes" : "No");
        SpanBuilder sb = new SpanBuilder(buffer);
        PowerReference.ToNearest(Produced.Value(), ref sb);
        ImGuiHelper.DrawTextWidget("Electrical output:"u8, sb);
        sb.Clear();
        if (Depleted == false) {
            ImGuiHelper.DrawTextWidget("Efficiency:"u8, Math.Round(Efficiency*100.0,2).ToString() + "%");
            sb.Clear();
            MassReference.ToNearest(ActiveMass, ref sb, 2);
            ImGuiHelper.DrawTextWidget("Active mass:"u8, sb);
        }
    }

    public void DrawPartInfo(Span<char> buf)
    {
        SpanBuilder sb = new(buf);

        MassReference.ToNearest(MassAtBom, ref sb);
        ImGuiHelper.DrawTextWidget("Initial active mass:"u8, sb);
        sb.Clear();
        ImGuiHelper.DrawTextWidget("Isotope:"u8, "Pu-238 (PuO₂)");
    }

    void IFlowManagerHost.OnDrawUi(IViewport inViewport, ref readonly double4x4 matrixVehicleAsmb2Ego)
    {
        OnDrawUi(inViewport, in matrixVehicleAsmb2Ego);
    }

    public override SaveDataBase? GetSaveData(ref uint localRunningId, ModuleStateList states)
    {
        if (!TryGetFrom(states, out StateList typeStates))
        {
            return null;
        }

        SaveData saveData = new SaveData
        {
            LocalInstanceId = localRunningId++,
            InstanceOf = TemplateId  
        };

        RtgState rtgState = typeStates.States[StatesIdx];
        saveData.ActiveMass = new MassReference(rtgState.Mass);
        saveData.Efficiency = new(Convert.ToSingle(rtgState.Efficiency));
        saveData.Depleted = rtgState.Depleted;

        return saveData;
    }

    public override void ApplySaveData(SaveDataBase saveDataBase, ModuleStateList states)
    {
        MassReference mass = ((SaveData)saveDataBase).ActiveMass;
        FloatReference efficiency = ((SaveData)saveDataBase).Efficiency;
        bool depleted = ((SaveData)saveDataBase).Depleted;
        if (states.TryGetTypeList(out StateList typeStates))
        {
            typeStates.GetModuleAndAllMutableStatesForInitialization(this).Module.ActiveMass = mass;
            typeStates.GetModuleAndAllMutableStatesForInitialization(this).Module.Efficiency = efficiency;
            typeStates.GetModuleAndAllMutableStatesForInitialization(this).Module.Depleted = depleted;
        }
    }
}