using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// PRUEBA DEL ANIMAL MIEMBRO DEL SANTUARIO (grupo 151; PB-171 lote M1, docs/fauna/miembro-animal.md). Los mismos casos que
/// CodeShip <c>fauna/domain/miembro-animal.test.ts</c>: edad, etapa, tamaño y vida en días del santuario; lecciones en orden;
/// su día de cría mientras aprende y su jornada cuando sabe todo (las horas dan la vuelta); turnos entre n sitios. Además, el
/// guardado en una línea y el enganche en <see cref="WorkRoster"/>. Lógica pura: no necesita escena.
/// </summary>
public class AnimalMemberTest : MonoBehaviour, ITestUnit
{
    public int Group => 151;
    public bool ParallelSafe => false;   // nace un animal en el almacén: otro reparto en paralelo lo vería

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<AnimalMemberTest>() == null) tr.gameObject.AddComponent<AnimalMemberTest>();
    }

    static readonly AnimalMember.Species S = new AnimalMember.Species
    {
        id = "prueba_m1", name = "Animal de prueba",
        stages = new[] { new AnimalMember.Stage(0, "Cría"), new AnimalMember.Stage(10, "Joven"), new AnimalMember.Stage(30, "Adulta") },
        lifeDays = 50, adultDays = 30, grows = 0.5f,
        lessons = new[] { "a", "b" },
        babyDay = new[] { new AnimalMember.Segment(0, "dormir", "Duerme"), new AnimalMember.Segment(8, "aprender", "Aprende"), new AnimalMember.Segment(20, "dormir", "Duerme") },
        workday = new[] { new AnimalMember.Segment(0, "dormir", "Duerme"), new AnimalMember.Segment(6, "trabajar", "Trabaja"), new AnimalMember.Segment(18, "dormir", "Duerme") },
    };

    public IEnumerator Run()
    {
        var m = new AnimalMember(S.id, 2, 5.25f);
        TestProbe.Begin("Animal miembro: edad, etapa, tamaño y vida en días del santuario");
        TestProbe.Near("antes de nacer, edad 0", m.Age(4f), 0f, 1e-4f);
        TestProbe.Near("un día después, edad 1", m.Age(6.25f), 1f, 1e-4f);
        TestProbe.Check("etapas: cría, joven, adulta", m.StageAt(S, 6f).label == "Cría" && m.StageAt(S, 5.25f + 12f).label == "Joven" && m.StageAt(S, 5.25f + 40f).label == "Adulta");
        TestProbe.Near("al nacer, tamaño 1", m.SizeAt(S, 5.25f), 1f, 1e-4f);
        TestProbe.Near("a medio crecer, 1,25", m.SizeAt(S, 5.25f + 15f), 1.25f, 1e-3f);
        TestProbe.Near("adulto, se queda en 1,5", m.SizeAt(S, 5.25f + 99f), 1.5f, 1e-3f);
        var insect = new AnimalMember.Species { stages = S.stages, adultDays = 30, grows = 0f, lifeDays = 50, lessons = S.lessons, babyDay = S.babyDay, workday = S.workday };
        TestProbe.Near("un insecto tras su última muda no crece (grows 0)", m.SizeAt(insect, 5.25f + 99f), 1f, 1e-4f);
        TestProbe.Check("vive 50 días: el 49 sí, el 50 no", m.AliveAt(S, 5.25f + 49f) && !m.AliveAt(S, 5.25f + 50f));
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Animal miembro: aprende lección a lección, en orden");
        TestProbe.Check("la siguiente es «a»", m.NextLesson(S) == "a");
        TestProbe.Check("«b» antes que «a» no cuenta", !m.Learn(S, "b") && m.lessons.Count == 0);
        bool ok = m.Learn(S, "a") && m.Learn(S, "b");
        TestProbe.Check("aprende «a» y luego «b»", ok && m.lessons.SequenceEqual(new[] { "a", "b" }));
        TestProbe.Check("ya no queda ninguna y sabe todo", m.NextLesson(S) == null && m.KnowsAll(S));
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Animal miembro: su día de cría mientras aprende, su jornada cuando sabe todo");
        TestProbe.Check("las horas dan la vuelta (7, 31 → trabaja; −1 → duerme)",
            AnimalMember.SegmentAt(S.workday, 7f).what == "trabajar" && AnimalMember.SegmentAt(S.workday, 31f).what == "trabajar" && AnimalMember.SegmentAt(S.workday, -1f).what == "dormir");
        var baby = new AnimalMember(S.id, 3, 5.25f);
        TestProbe.Check("a las 10, la cría aprende y el que sabe todo trabaja", baby.SegmentAt(S, 10f).what == "aprender" && m.SegmentAt(S, 10f).what == "trabajar");
        int[] t = new[] { 6f, 9f, 12f, 15f, 17.99f }.Select(h => AnimalMember.TurnAt(h, 6f, 18f, 4)).ToArray();
        TestProbe.Check("las horas 6–18 se reparten por turnos entre 4 sitios", t.SequenceEqual(new[] { 0, 1, 2, 3, 3 }) && AnimalMember.TurnAt(2f, 6f, 18f, 4) == 0 && AnimalMember.TurnAt(20f, 6f, 18f, 4) == 3, string.Join(",", t));
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Animal miembro: guardado y jornada en el reparto");
        AnimalMember back = AnimalMember.Parse(m.Serialize());
        TestProbe.Check("se guarda y se lee en una línea", back != null && back.species == m.species && back.n == 2 && Mathf.Abs(back.born - 5.25f) < 1e-5f && back.lessons.SequenceEqual(m.lessons), m.Serialize());
        TestProbe.Check("una línea rota no da miembro", AnimalMember.Parse("x|y") == null && AnimalMember.Parse("") == null);
        TestProbe.Check("la especie de prueba se registra; una con «|» en un id, no", AnimalMemberStore.Register(S)
            && !AnimalMemberStore.Register(new AnimalMember.Species { id = "mal|id", stages = S.stages, babyDay = S.babyDay, workday = S.workday, lifeDays = 1, lessons = new string[0] }));
        var r = new WorkRoster(); r.areas.Add("Cocina"); r.Add("Amykhuz");
        r.animalSource = new List<AnimalMember> { m, baby, new AnimalMember(S.id, 1, -60f) };   // el n.º 1 ya no vive
        WorkRoster.DayPlan p = r.Plan(6, new List<WorkRoster.Mission> { new WorkRoster.Mission("Cocina", "test_m1_coc", "Cocinar", 1f) });
        TestProbe.Check("el plan del día lleva a los vivos: el que sabe todo con su jornada, la cría con su día de cría",
            p.animals.Count == 2 && p.animals.Any(a => a.member == m && a.day == S.workday) && p.animals.Any(a => a.member == baby && a.day == S.babyDay), $"{p.animals.Count} animales");
        TestProbe.Check("los animales no quitan trabajo a las personas", p.work.Any(a => a.worker.name == "Amykhuz"));
        // Sin fuente propia, el reparto lee el almacén; en pruebas es una lista aparte que no toca la partida guardada.
        AnimalMemberStore.Reset();
        AnimalMember born = AnimalMemberStore.Born(S.id, 6f);
        bool learnt = AnimalMemberStore.Learn(born, "a") && AnimalMemberStore.Learn(born, "b");
        var r2 = new WorkRoster(); r2.areas.Add("Cocina"); r2.Add("Amykhuz");
        WorkRoster.DayPlan p2 = r2.Plan(7, new List<WorkRoster.Mission> { new WorkRoster.Mission("Cocina", "test_m1_coc", "Cocinar", 1f) });
        TestProbe.Check("sin fuente propia, el reparto lee el almacén (n.º 1 nacido y enseñado, con su jornada)",
            born.n == 1 && learnt && p2.animals.Count == 1 && p2.animals[0].member == born && p2.animals[0].day == S.workday, $"{p2.animals.Count} animales");
        AnimalMemberStore.Reset();
        AnimalMemberStore.Unregister(S.id);
        TestProbe.End();
        yield return null;
    }
}
