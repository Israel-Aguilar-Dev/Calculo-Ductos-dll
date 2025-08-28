using System.Text.Json;

namespace Calculo_ductos.Context
{
    using Config;
    using Params;
    using Utils;
    using static Calculo_ductos.Params.Component;
    using static Calculo_ductos.Params.Floor;

    internal class ContextDucts : IDisposable
    {
        private bool isDisposed;
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (isDisposed) return;
            if (disposing)
            {
                // free managed resources
            }

            isDisposed = true;
        }

        ~ContextDucts()
        {
            // Finalizer calls Dispose(false)
            Dispose(false);
        }

        public Dictionary<DuctPiece.TypeDuct, int> CalculateDucts(string paramsJson) {
        //public List<string> CalculateDucts(string paramsJson) {

            List<string> result = new List<string>();
            Dictionary<DuctPiece.TypeDuct, int> counter = InitDuctsCounter();
            try
            {
                var floors = GetFloors(paramsJson);
                

                //foreach (Floor floor in floors)
                //{
                //    Dictionary<DuctPiece.TypeDuct, int> positions = PositionDucts(floor, out var heightAvaible);
                //    SumDucts(counter, positions);
                //    Console.WriteLine($" Piso: {floor.Name.ToUpper()} se acomodaran los siguientes ductos:");
                //    Console.WriteLine($"   Ductos: {string.Join(",", positions.Select(kv => $"{kv.Key} - {kv.Value}"))} ");
                //    Console.WriteLine($"   Con una diferencia: {heightAvaible} mts {(heightAvaible > 0.3m ? "RECALCULAR" : "")}");
                //}
                //counter[DuctPiece.TypeDuct.A2] = counter[DuctPiece.TypeDuct.S4] + counter[DuctPiece.TypeDuct.C4];
                //Console.WriteLine($"==TOTALES: {string.Join(",", counter.Select(kv => $"{kv.Key} - {kv.Value}"))} ========");

            }
            catch (Exception ex)
            {
                return InitDuctsCounter();
            }
            //return result;
            return counter;
        }

        public Duct CalculateDuctsByFloor(string paramsJson)
        {
            //public List<string> CalculateDucts(string paramsJson) {
            Duct duct = new Duct();
            List<Floor> calculatedFloors = new List<Floor>();
            List<string> result = new List<string>();
            Dictionary<DuctPiece.TypeDuct, int> counter = InitDuctsCounter();
            try
            {
                duct = GetDuct(paramsJson);


                foreach (Floor floor in duct.floors)
                {
                    floor.Ducts = PositionDucts(floor, out var heightAvaible);
                    //SumDucts(counter, positions);
                    var a2 = floor.Ducts.FirstOrDefault(duct => duct.Type == DuctPiece.TypeDuct.A2);
                    var s4 = floor.Ducts.FirstOrDefault(duct => duct.Type == DuctPiece.TypeDuct.S4);
                    var c4 = floor.Ducts.FirstOrDefault(duct => duct.Type == DuctPiece.TypeDuct.C4);

                    a2.Count = s4.Count + c4.Count;

                    // estos cambios para el los pisos de descarga y ventilacion es porque se queria que los ductos A2 estuvieran en el piso terminado 
                    if (floor.Type.Equals(Floor.TypeFloor.last))
                        a2.Count = 0;
                    
                    if (floor.Type.Equals(Floor.TypeFloor.discharge))
                        a2.Count = 1;
                    
                    floor.HeightAvailable = heightAvaible;
                }
                //duct.floors = calculatedFloors;
                CalculateComponents(duct);
            }
            catch (Exception ex)
            {
                return duct;
            }
            //return result;
            return duct;
        }
        public void CalculateComponents(Duct duct)
        {
            List<Component> result = InitComponentList();
            var sumPieces = duct.floors.SumDuctPieces();
            var par = duct.floors.Count % 2 == 0;
            //var division = duct.floors.Count / 2;
            var gates = sumPieces.Where(duct => duct.Type == DuctPiece.TypeDuct.C4).Sum(piece => piece.Count);
            var firstFloor = duct.floors.FirstOrDefault(f => f.Type == TypeFloor.discharge);
            var lastFloor = duct.floors.FirstOrDefault(f => f.Type == TypeFloor.last);

            for (int i = 0; i < result.Count; i++)
            {
                var temp = result[i];
                //CalculateComponent(duct.floors.Count, sumPieces, duct.NeedChimmey,duct.floors.FirstOrDefault(f=>f.Type==TypeFloor.discharge).Discharge, ref temp);
                switch (temp.Type)
                {
                    case TypeComponent.XN: temp.Count = duct.floors.Count - 2; break;
                    case TypeComponent.XNF: temp.Count = 1; break;
                    case TypeComponent.Sprinkler: temp.Count = duct.NeedSprinkler ? (gates / 2) + 1 : 0; break;
                    case TypeComponent.Gate: temp.Count = gates; break;
                    case TypeComponent.Guillotine: temp.Count = firstFloor.Discharge == TypeDischarge.guilloutine ? 1 : 0; break;
                    case TypeComponent.Discharge: temp.Count = firstFloor.Discharge == TypeDischarge.discharge ? 1 : 0; break;
                    case TypeComponent.TVA: temp.Count = lastFloor.NeedChimney ? 0 : 1; break;
                    case TypeComponent.DisinfectionSystem: temp.Count = duct.NeedDesinfectionSystem ? 1 : 0; break;
                    case TypeComponent.Chimney: temp.Count = lastFloor.NeedChimney ? 1 : 0; break;
                }
            }
            duct.Components = result;
        }

        public Dictionary<DuctPiece.TypeDuct, int> InitDucts()
        {
            return InitDuctsCounter();  
        }

        private List<Floor> GetFloors(string paramsJson) {
            try
            {
                return JsonSerializer.Deserialize<List<Floor>>(paramsJson);
            }
            catch (Exception ex)
            {
                return new List<Floor>();
            }
        }
        private Duct GetDuct(string paramsJson)
        {
            try
            {
                return JsonSerializer.Deserialize<Duct>(paramsJson);
            }
            catch (Exception ex)
            {
                return new Duct();
            }
        }

        private List<DuctPiece> PositionDucts(Floor floor, out decimal heightAvaible)
        {
            //bool canPosition = true;
            heightAvaible = floor.Height;

            List<DuctPiece> results = Ducts.GetAllDucts();

                switch (floor.Type)
                {
                    case Floor.TypeFloor.discharge: 
                        CalculateDischargeLevel(ref results,ref heightAvaible, floor.Discharge, floor.NeedAntiImpact); break;
                    case Floor.TypeFloor.common: { 
                        if (heightAvaible >= 4.5m) 
                            CalculateDoubleLevel(ref results, ref heightAvaible, floor.NeedGate);
                        else
                            CalculateCommonLevel(ref results, ref heightAvaible, floor.NeedGate);
                        };break;
                    case Floor.TypeFloor.last:
                    {
                        if (floor.NeedChimney)
                        {
                            heightAvaible += 0.9m;
                            if (heightAvaible > 4.5m)
                                CalculateDoubleLevel(ref results, ref heightAvaible, floor.NeedGate, true);
                            else
                                CalculateCommonLevel(ref results, ref heightAvaible, floor.NeedGate, true);
                        }
                        else
                        CalculateLastLevelWithoutChimney(ref results, ref heightAvaible, floor.NeedGate); break;
                    }
                }

           
            
            return results;
        }

        private List<Component> InitComponentList()
        {
            List<Component> components = Components.GetAllComponents();

            return components;
        }

        private Dictionary<DuctPiece.TypeDuct, int> InitDuctsCounter()
        {
            Dictionary<DuctPiece.TypeDuct, int> counter = new Dictionary<DuctPiece.TypeDuct, int>();

            foreach (DuctPiece duct in Ducts.GetAllDucts())
            {
                counter.Add(duct.Type, 0);
            }

            return counter;
        }

        private void CalculateDischargeLevel(ref List<DuctPiece> results, ref decimal heightAvaible, TypeDischarge typeDischarge, bool needAntiImpact)
        {
            Stack<DuctPiece> currentStack = new Stack<DuctPiece>();

            var intents = 0;
            var ductPiecesAvailable = Ducts.GetConfigDischargeLevel();
            
            //Se resta la altura para el bote de basura o descargador
            // descargador 2.3 m
            // guillotina + antiimpactos 2.4 m
            // quillotina 1.5 m
            heightAvaible -= typeDischarge == TypeDischarge.guilloutine ? needAntiImpact ? 2.42m : 1.5m : 2.3m;

            var oldBiggerDuct = ductPiecesAvailable.OrderByDescending(d => d.Height).FirstOrDefault();

            Recalculate:
            
            foreach (DuctPiece duct in ductPiecesAvailable)
            {
                var ductPiece = new DuctPiece(duct);
                CalculateDucts(ref currentStack, ref heightAvaible, ductPiece);                
            }

            if ((heightAvaible <= 0.3m || intents >= 3) && IsConsecutive(currentStack) )
            {
                //Se pasa el total de ductos a la lista global despiece
                foreach (var duct in currentStack)
                {
                    var ductPiece = results.FirstOrDefault(p => p.Type == duct.Type);
                    ductPiece.Count ++;
                }
            }
            else
            {
                var intentsBigger = 0;
                BiggerDuct:
                var biggerCount = currentStack.GroupBy(p => p.Type ).Where(p => p.Key == oldBiggerDuct.Type).Count();

                if (biggerCount > 0)
                {
                    var ductPop = new DuctPiece();
                    do
                    {
                        ductPop = currentStack.Pop();
                        heightAvaible += ductPop.Height;
                    } while (ductPop.Type != oldBiggerDuct.Type);

                    ductPiecesAvailable.Remove(oldBiggerDuct);
                }
                else {
                    intentsBigger++;
                    oldBiggerDuct = ductPiecesAvailable.Where(d => d.Type != oldBiggerDuct.Type && d.Type != DuctPiece.TypeDuct.C4).OrderByDescending(d => d.Height).FirstOrDefault();
                    if(intentsBigger < 2)
                    goto BiggerDuct;
                }
                
                intents++;
                goto Recalculate;
            }
        }

        private void CalculateLastLevelWithoutChimney(ref List<DuctPiece> results, ref decimal heightAvaible, bool needGate)
        {

            foreach (DuctPiece duct in Ducts.GetConfigLastLevel())
            {    
                var ductPiece = results.FirstOrDefault(piece => piece.Type == duct.Type);

                switch (duct.Type)
                {
                    case DuctPiece.TypeDuct.C4:
                        {
                            heightAvaible -= duct.Height;
                            if (needGate)
                            {
                                ductPiece.Count++;
                            }
                            else
                            {
                                var ductPieceS4 = results.FirstOrDefault(piece => piece.Type == DuctPiece.TypeDuct.S4);
                                ductPieceS4.Count++;
                            }
                        }; break;
                    case DuctPiece.TypeDuct.B3:
                    case DuctPiece.TypeDuct.B2:
                        {
                            ductPiece.Count++;
                            heightAvaible -= duct.Height;
                        }; break;
                } 
            }
        }
        private void CalculateDoubleLevel(ref List<DuctPiece> results, ref decimal heightAvaible, bool needGate, bool isLastLevel = false)
        {
            Stack<DuctPiece> currentStack = new Stack<DuctPiece>();

            var intents = 0;
            var ductPiecesAvailable = Ducts.GetConfigDoubleLevel();
            var oldBiggerDuct = ductPiecesAvailable.Where(d => d.Type != DuctPiece.TypeDuct.C4).OrderByDescending(d => d.Height).FirstOrDefault();
            var c4Duct = ductPiecesAvailable.Where(d => d.Type == DuctPiece.TypeDuct.C4).FirstOrDefault();

            Recalculate:
            #region Recalculate
                
            foreach (DuctPiece duct in ductPiecesAvailable)
            {
                var ductPiece = new DuctPiece(duct);

                switch (duct.Type)
                {
                    case DuctPiece.TypeDuct.C4:
                        if (needGate)
                            CalculateDucts(ref currentStack, ref heightAvaible, ductPiece);
                        else
                            CalculateDucts(ref currentStack, ref heightAvaible, new DuctPiece { Name = duct.Name, Height = 1.20m, Type = DuctPiece.TypeDuct.S4 });  
                        break;
                    default:
                        CalculateDucts(ref currentStack, ref heightAvaible, ductPiece); break;
                }
            }

            if ((heightAvaible <= 0.3m || intents >= 3) && IsConsecutive(currentStack, isLastLevel))
            {
                //Se pasa el total de ductos a la lista global despiece
                foreach (var duct in currentStack)
                {
                    var ductPiece = results.FirstOrDefault(p => p.Type == duct.Type);
                    ductPiece.Count ++;
                }
            }
            else
            {
                var intentsBigger = 0;
                BiggerDuct:
                var biggerCount = currentStack.GroupBy(p => p.Type).Where(p => p.Key == oldBiggerDuct.Type).Count();
                if (biggerCount > 0)
                {
                    var ductPop = new DuctPiece();
                    do
                    {
                        ductPop = currentStack.Pop();
                        heightAvaible += ductPop.Height;
                    } while (ductPop.Type != oldBiggerDuct.Type);

                    ductPiecesAvailable.Remove(oldBiggerDuct);
                    ductPiecesAvailable.Remove(c4Duct);
                }
                else
                {
                    oldBiggerDuct = ductPiecesAvailable.Where(d => d.Type != oldBiggerDuct.Type && d.Type != DuctPiece.TypeDuct.C4).OrderByDescending(d => d.Height).FirstOrDefault();
                    goto BiggerDuct;
                }

                intents++;
                goto Recalculate;
            }
            #endregion
        }

        private void CalculateCommonLevel(ref List<DuctPiece> results, ref decimal heightAvaible, bool needGate, bool isLastLevel = false)
        {
            if (heightAvaible <= 0) return; // Validación de altura disponible

            Stack<DuctPiece> currentStack = new Stack<DuctPiece>();

            var intents = 0;
            var ductPiecesAvailable = Ducts.GetConfigCommonLevel();

            var oldBiggerDuct = ductPiecesAvailable.Where(d => d.Type!=DuctPiece.TypeDuct.C4).OrderByDescending(d => d.Height).FirstOrDefault();
            var c4Duct = ductPiecesAvailable.Where(d => d.Type == DuctPiece.TypeDuct.C4).FirstOrDefault();

            Recalculate:
            #region Recalculate
              
            foreach (DuctPiece duct in ductPiecesAvailable)
                {
                var ductPiece = new DuctPiece(duct);
                switch (duct.Type)
                {
                    case DuctPiece.TypeDuct.C4:
                        if (needGate)
                            CalculateDucts(ref currentStack, ref heightAvaible, duct);
                        else
                            CalculateDucts(ref currentStack, ref heightAvaible, new DuctPiece { Name = duct.Name, Height = 1.20m, Type = DuctPiece.TypeDuct.S4 });
                        break;
                    default:
                        CalculateDucts(ref currentStack, ref heightAvaible, duct);
                    break;
                }
            }

            if ((heightAvaible <= 0.3m || intents >= 3) && IsConsecutive(currentStack, isLastLevel))
            {
                //Se pasa el total de ductos a la lista global despiece
                foreach (var duct in currentStack)
                {
                    var ductPiece = results.FirstOrDefault(p => p.Type == duct.Type);
                    ductPiece.Count ++;
                }
            }
            else
            {       
                BiggerDuct:
               
                var biggerCount = currentStack.GroupBy(p => p.Type).Where(p => p.Key == oldBiggerDuct.Type).Count();

                if (biggerCount > 0)
                {
                    var ductPop = new DuctPiece();
                    do
                    {
                        ductPop = currentStack.Pop();
                        heightAvaible += ductPop.Height;
                    } while (ductPop.Type != oldBiggerDuct.Type);

                    ductPiecesAvailable.Remove(oldBiggerDuct);
                    ductPiecesAvailable.Remove(c4Duct);
                }
                else
                {
                    oldBiggerDuct = ductPiecesAvailable.Where(d => d.Type != oldBiggerDuct.Type && d.Type != DuctPiece.TypeDuct.C4).OrderByDescending(d => d.Height).FirstOrDefault();
                    goto BiggerDuct;
                }
                intents++;
                goto Recalculate;
            }
            #endregion
        }

        private void CalculateDucts(ref Stack<DuctPiece> stack, ref decimal availableHeight, DuctPiece duct)
        {
            if (duct.Type == DuctPiece.TypeDuct.C4 || duct.Type == DuctPiece.TypeDuct.S4)
            { 
                stack.Push(duct);
                availableHeight -= duct.Height;
            }
            else
            {
                while (availableHeight >= duct.Height)
                {
                    stack.Push(duct);
                    availableHeight -= duct.Height;
                }
            }
        }
        private bool IsConsecutive(Stack<DuctPiece> stack, bool isLastLevel = false)
        {
            var result = true;
            var list = stack.Reverse().ToList();
            list.RemoveAt(0);
            if (list.Count == 0) return true;

            for (int i = 0; i < list.Count - 1; i++)
            {
                if (Math.Abs(list[i].GetWeight() - list[i + 1].GetWeight()) > 1)
                {
                    result = false; 
                }
            }

            if (list.Last().GetWeight() == 4 && isLastLevel)
                result = false;
            return result;
        }
    }
}
