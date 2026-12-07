using System.Collections;
using UnityEngine;

/// <summary>
/// TEST DE DATOS DE LOS MICROCOSMOS GRIEGOS (docs/microcosmos/microcosmos-grecia.md; grupo 158). Datos puros, sin cargar escenas: cada paso con reto
/// tiene su reto, cada reto es un ejercicio de ordenar con su fuente y con bloques que sobran, cada pregunta del jugador tiene su respuesta, los
/// retos y diálogos están en el catálogo de CodeChallenges, y cada microcosmos tiene su piso, su fecha, su región griega y su mapa hecho.
/// </summary>
public class GreciaDatosTest : MonoBehaviour, ITestUnit
{
    public int Group => 158;
    public bool ParallelSafe => true;

    static readonly (string scene, string display, string platform, int year, int retos)[] Cases =
    {
        (GreekMicrocosmos.Academia, "Academia", "Classroom_Area", -360, 7),
        (GreekMicrocosmos.Republica, "Calípolis", "Assembly_Area", -375, 9),
        (GreekMicrocosmos.Liceo, "Liceo", "Classroom_Area", -330, 9),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<GreciaDatosTest>() == null) tr.gameObject.AddComponent<GreciaDatosTest>();
    }

    public IEnumerator Run()
    {
        foreach (var c in Cases)
        {
            TestProbe.Begin($"Microcosmos griegos (datos): {c.display}");
            int withReto = 0; bool allFound = true, allGood = true, asks = true;
            foreach (GreekMicrocosmos.Paso p in GreekMicrocosmos.Historia(c.scene))
            {
                if (string.IsNullOrEmpty(p.reto)) continue;
                withReto++;
                GreekMicrocosmos.Reto r = GreekMicrocosmos.FindReto(p.reto);
                if (r == null) { allFound = false; continue; }
                CodeExercise e = GreekMicrocosmos.Exercise(r, p.partner);
                if (e.kind != CodeExercise.Kind.Order || e.solution.Length != r.steps.Length || !e.HasDistractors || string.IsNullOrEmpty(e.source)) allGood = false;
                if (r.asks.Length != r.steps.Length) asks = false;
                if (CodeChallenges.Find(r.id) == null) allFound = false;
            }
            TestProbe.Check($"sus {c.retos} pasos con reto tienen su reto en el catálogo", withReto == c.retos && allFound, $"{withReto}");
            TestProbe.Check("cada reto: ordenar las respuestas, con fuente y con bloques que sobran", allGood);
            TestProbe.Check("cada respuesta tiene la pregunta del jugador", asks);
            TestProbe.Check("todos sus retos van a su escena", CodeChallenges.ForScene(c.scene).Count >= c.retos, $"{CodeChallenges.ForScene(c.scene).Count}");

            MicroFloors.Match f = MicroFloors.Of(c.display);
            TestProbe.Check($"su piso es {c.platform}", f != null && f.platform == c.platform, f != null ? f.platform : "sin piso");
            var era = Eras.OfMicrocosmos(c.display);
            TestProbe.Check($"su año es {Eras.Format(c.year)}", era.HasValue && era.Value.year == c.year, era.HasValue ? $"{era.Value.year}" : "sin fecha");
            TestProbe.Check("su región es el Egeo", MicroStyles.RegionOf(c.display) == MicroStyles.Region.Egeo, MicroStyles.RegionOf(c.display).ToString());
            MicroStoryMaps.Map m = MicroStoryMaps.For(c.display);
            TestProbe.Check("su mapa a mano está HECHO, con ≥ 40 plantas, ≥ 8 bichos y ≥ 4 edificios", MicroStoryMaps.Authored(c.display) && m.PlantCount >= 40 && m.AnimalCount >= 8 && m.buildings.Length >= 4,
                m != null ? $"{m.PlantCount} plantas, {m.AnimalCount} bichos, {m.buildings.Length} edificios" : "sin mapa");
            TestProbe.Check("su luz es la de Atenas", SolarPosition.GeoOf(c.display, out float lat, out float lon, out _) && Mathf.Abs(lat - 37.98f) < 0.1f && Mathf.Abs(lon - 23.72f) < 0.1f);
            yield return null;
        }
        TestProbe.Begin("Microcosmos griegos (datos): los diálogos de la Academia");
        bool dialogs = GreekMicrocosmos.DialogosAcademia.Length == 4;
        foreach (GreekMicrocosmos.Dialogo d in GreekMicrocosmos.DialogosAcademia) { CodeExercise e = CodeChallenges.Find(d.id); if (e == null || !e.dialogue || !e.HasDistractors) dialogs = false; }
        TestProbe.Check("cuatro diálogos (Aristóteles, Espeusipo, Filipo y Axiotea), retos de diálogo con lo que nunca dirían", dialogs);
        TestProbe.Check("los pasos con número sobran con su valor falso (la lucha: 2 derribos)", GreekMicrocosmos.Exercise(GreekMicrocosmos.FindReto("aca-lucha"), "Platón").Block("x2")?.pseudo.Contains("2 veces") == true);
    }
}
