# Fuel to watts of heat per kilogram
fuel_heat_output = {
    "Pu-238": 570.0
}

# Fuel half-life in seconds
fuel_halflife = {
    "Pu-238": 87.74*365*24*3600
}

def nuclear_mass_left(fuel_type: str, m_0: float, delta_t: float):
    return m_0*(1/2)**(delta_t/fuel_halflife[fuel_type])

EFFICIENCY_HALFLIFE = 35*365*24*3600

def efficiency_left(eta_0: float, delta_t: float):
    return eta_0*(1/2)**(delta_t/EFFICIENCY_HALFLIFE)

def watts(fuel_type: str, eta: float, m: float):
    return m*fuel_heat_output[fuel_type]*eta

TIME_STEP = 1/100

def main():
    t = 0
    last_t = 0
    current_mass = 7.6 # kilograms
    efficiency = 0.063 # 6.3%
    current_production = 0.0 # watts

    while True:
        t += TIME_STEP
        if t > 0.5:
            print(f"Electrical output: {current_production} W")
            print(f"Efficiency: {efficiency}%")
            print(f"Nuclear mass: {current_mass} kg")
            break
        delta_t = t - last_t
        last_t = t
        current_mass = nuclear_mass_left("Pu-238", current_mass, delta_t)
        efficiency = efficiency_left(efficiency, delta_t)
        current_production = watts("Pu-238", efficiency, current_mass)

        if current_mass < 3.8:
            print(f"Half life reached in simulation at t={t/(365*24*3600)} yr with {current_mass}kg")
            break

if __name__ == "__main__":
    main()