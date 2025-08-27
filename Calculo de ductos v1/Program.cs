// See https://aka.ms/new-console-template for more information
using System.Collections.Generic;
using Calculo_ductos.Params;
using Newtonsoft.Json;

//Console.WriteLine("Hello, World!");
Console.WriteLine("Ingresa cuantos pisos tienes");
int floorsCount = Convert.ToInt32(Console.ReadLine());
List<object> floors = new List<object>();

bool needChimney = false;
for (int i = 0; i < floorsCount; i++)
{
    Console.WriteLine($"Escribe el nombre del piso: {i}");
    string name = Console.ReadLine();
    Console.WriteLine($"Escribe la altura del piso: {name}  en metros");
    float height = Convert.ToSingle(Console.ReadLine());
    
    Console.WriteLine($"¿Necesita compuerta el piso {name} ? (Y/N)");
    needGate:
    string response = Console.ReadLine();
    if (response.Length == 0 || response.Length > 1)
    {
        Console.WriteLine("Por favor ingresa una respuesta valida (Y/N)");
        goto needGate;
    }
    if (!response.ToUpper().Equals("Y") && !response.ToUpper().Equals("N"))
    {
        Console.WriteLine("Por favor ingresa una respuesta valida (Y/N)");
        goto needGate;
    }
    bool needGate = response.ToUpper().Equals("Y");
    Console.WriteLine("Seleccione que tipo de piso es: \n 1 - Descarga \n 2 - Normal \n 3 - Ventilacion");
    typeFloor:
    response = Console.ReadLine();
    if (response.Length == 0 || response.Length > 1)
    {
        Console.WriteLine("Por favor ingresa una respuesta valida (1,2,3)");
        goto typeFloor;
    }
    if (!Int32.TryParse(response, out int selection))
    {
        Console.WriteLine("Por favor ingresa una respuesta valida (1,2,3)");
        goto typeFloor;
    }
    Floor.TypeFloor typeFloor = Floor.TypeFloor.common;
    switch (selection)
    {
        case 1: typeFloor = Floor.TypeFloor.discharge; break;
        case 2: typeFloor = Floor.TypeFloor.common; break;
        case 3: typeFloor = Floor.TypeFloor.last; break;
        default: {
                Console.WriteLine("Por favor ingresa una respuesta valida (1,2,3)");
                goto typeFloor;
            }
    }
    if (selection == 3)
    {
        Console.WriteLine($"¿Necesita chimenea el piso {name} ? (Y/N)");
        response = Console.ReadLine();
        needChimney = response.Equals("Y");
    }
    

    floors.Add(new {Name = name, Height = height, NeedGate = needGate, Type = typeFloor, NeedChimney = needChimney });
}
string json = JsonConvert.SerializeObject(floors);
//var result = Calculo_ductos.Facade.CalculateDucts(json);
//var components = Calculo_ductos.Facade.CalculateComponents(floors.Count, result, needChimney);
//foreach (var item in result)
//    Console.WriteLine(item);


