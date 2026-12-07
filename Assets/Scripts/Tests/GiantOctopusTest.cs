using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// PRUEBA DEL PULPO GIGANTE (grupo 152; PB-171 lote M2, docs/fauna/pulpo-gigante.md). Los mismos casos que CodeShip <c>pulpo.test.ts</c>,
/// <c>pulpo-miembro.test.ts</c> y <c>pulpo-lecciones.test.ts</c> (85f426f): el huevo pasa sus estadios en orden y sin saltos, con las dos inversiones,
/// gasta el vitelo y nace con brazos cortos; nada encoge; llega a dos tercios del globo de joven; el reloj espera una hora real antes del
/// siguiente huevo; su ciclo de vida, sus lecciones en orden y su jornada con los árboles por turnos; cada lección es una misión de retos con
/// fuente y errores. Lógica pura: no necesita escena.
/// </summary>
public class GiantOctopusTest : MonoBehaviour, ITestUnit
{
    public int Group => 152;
    public bool ParallelSafe => true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<GiantOctopusTest>() == null) tr.gameObject.AddComponent<GiantOctopusTest>();
    }

    public IEnumerator Run()
    {
        TestProbe.Begin("Pulpo gigante: el huevo pasa sus estadios en orden, sin saltos");
        var st = GiantOctopus.Stages;
        bool ordered = true; for (int i = 1; i < st.Length; i++) ordered &= st[i].at > st[i - 1].at;
        TestProbe.Check("los estadios, en orden", ordered);
        TestProbe.Check("I–VI al principio, XIX a 0,85, la eclosión a 1", GiantOctopus.StageAt(0).naef == "I–VI" && GiantOctopus.StageAt(0.85f).naef == "XIX" && GiantOctopus.StageAt(1f).label.StartsWith("Eclosión"));
        TestProbe.Near("a mitad del huevo, −15 días", GiantOctopus.LookAt(0.5f).days, -15f, 1e-3f);
        float bud = GiantOctopus.KOf(GiantOctopus.Days.Bud);
        TestProbe.Check("el cuerpo aparece en el esbozo (VIII)", !GiantOctopus.LookAt(bud - 0.01f).body && GiantOctopus.LookAt(bud).body);
        string jump = null;
        for (float k = 0; k < GiantOctopus.Gone && jump == null; k += 0.001f)
        {
            GiantOctopus.Look a = GiantOctopus.LookAt(k), b = GiantOctopus.LookAt(k + 0.001f);
            float[] x = { a.cap, a.capPole, a.yolk, a.yolkW, a.turn, a.curl, a.beat, a.chromato, a.eyeDark, a.chorion, a.@out, a.down, a.nozzle, a.jet };
            float[] y = { b.cap, b.capPole, b.yolk, b.yolkW, b.turn, b.curl, b.beat, b.chromato, b.eyeDark, b.chorion, b.@out, b.down, b.nozzle, b.jet };
            for (int i = 0; i < x.Length; i++) if (Mathf.Abs(y[i] - x[i]) >= 0.1f) jump = $"valor {i} en k {k:0.000}";
            if (Mathf.Abs(b.days - a.days) >= 0.05f) jump = $"días en k {k:0.000}";
        }
        TestProbe.Check("la transición es fluida: nada cambia de golpe", jump == null, jump);
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Pulpo gigante: dos inversiones, el vitelo, nace con brazos cortos y sale por la boquilla");
        TestProbe.Check("el casquete pasa del extremo libre al del pedúnculo (VII)", GiantOctopus.LookAt(0.1f).capPole == 0f && Mathf.Abs(GiantOctopus.LookAt(0.3f).capPole - Mathf.PI) < 1e-4f);
        TestProbe.Check("se da la vuelta en el XIX", GiantOctopus.LookAt(0.79f).turn == 0f && GiantOctopus.LookAt(0.9f).turn == 1f);
        TestProbe.Check("se enrosca solo mientras se da la vuelta", GiantOctopus.LookAt(0.7f).curl == 0f && GiantOctopus.LookAt(0.82f).curl > 0.95f && GiantOctopus.LookAt(0.95f).curl < 1e-6f);
        TestProbe.Check("gasta el vitelo: nada al nacer", GiantOctopus.LookAt(0.5f).yolk > GiantOctopus.LookAt(0.75f).yolk && GiantOctopus.LookAt(0.75f).yolk > GiantOctopus.LookAt(0.9f).yolk && GiantOctopus.LookAt(1f).yolk == 0f);
        bool day0 = true; for (float k = 1f; k <= GiantOctopus.Gone; k += 0.005f) day0 &= GiantOctopus.LookAt(k).days == 0f;
        TestProbe.Check("tras nacer es el mismo modelo del día 0, brazos de 0,3 mantos", day0 && Mathf.Abs(GiantOctopus.ProportionsAt(0).arm - 0.3f) < 1e-5f);
        TestProbe.Check("sale el manto primero, baja a la boquilla y por ella al mar",
            GiantOctopus.LookAt(1f).@out == 0f && GiantOctopus.LookAt(GiantOctopus.Out).@out == 1f && GiantOctopus.LookAt(GiantOctopus.Nozzle).down == 1f
            && GiantOctopus.LookAt(GiantOctopus.Gone).nozzle == 1f && GiantOctopus.StageAt(1.05f).label.Contains("boquilla"));
        TestProbe.Near("el huevo, medio globo", GiantOctopus.EggLength * GiantOctopus.HatchlingOfGlobe, 0.5f, 1e-5f);
        TestProbe.Check("tras nacer no queda ninguna caja sólida", GiantOctopus.EggSolid(0.999f) && !GiantOctopus.EggSolid(1f) && !GiantOctopus.EggSolid(GiantOctopus.Gone + 0.5f));
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Pulpo gigante: crece sin encoger; dos tercios del globo de joven; una hora hasta el siguiente huevo");
        TestProbe.Check("pequeño al nacer, más de dos tercios de adulto", GiantOctopus.Span(0) < 0.25f && GiantOctopus.Span(GiantOctopus.Days.Adult) > 0.66f, $"{GiantOctopus.Span(0):0.000} · {GiantOctopus.Span(GiantOctopus.Days.Adult):0.000}");
        int reach = Enumerable.Range(0, 300).FirstOrDefault(d => GiantOctopus.Span(d) >= 0.66f);
        TestProbe.Check("llega a dos tercios de joven: tras asentarse y antes de adulto", reach > GiantOctopus.Days.Settles && reach < GiantOctopus.Days.Adult, $"día {reach}");
        bool grows = true; for (int d = 0; d < 540; d++) grows &= GiantOctopus.Span(d + 1) >= GiantOctopus.Span(d) - 1e-6f;
        TestProbe.Check("nunca encoge", grows);
        MorphLibrary.Species s0 = GiantOctopus.SkeletonAt(0), sa = GiantOctopus.SkeletonAt(GiantOctopus.Days.Adult), lib = MorphLibrary.Get(GiantOctopus.MorphId);
        TestProbe.Check("su esqueleto es el de la librería de morfología, con los mismos huesos a toda edad", lib != null && s0 != null && s0.skeleton.Length == lib.skeleton.Length && sa.skeleton.Length == lib.skeleton.Length);
        if (s0 != null && sa != null)
        {
            TestProbe.Near("al nacer, los brazos miden una décima de los del adulto (0,3 frente a 3 mantos)", s0.Bone("brazo-der-1-0").size.z / sa.Bone("brazo-der-1-0").size.z, 0.1f, 1e-3f);
            TestProbe.Check("al nacer tiene 3 ventosas por brazo", s0.WithRole("ventosa").Count(b => b.side > 0 && b.index == 1 && b.size.x > 0f) == 3);
        }
        float kk = 0; for (int s = 0; s < 60; s++) kk = GiantOctopus.Advance(kk, 1, 1);
        TestProbe.Near("con 1 minuto de ajuste, nace al minuto", kk, 1f, 1e-3f);
        for (int s = 0; s < 8; s++) kk = GiantOctopus.Advance(kk, 1, 1);
        TestProbe.Check("ha salido y el globo espera casi una hora", kk > GiantOctopus.Gone && GiantOctopus.NextEggIn(kk, 1) > 59 * 60 - 10, $"{GiantOctopus.NextEggIn(kk, 1):0} s");
        for (int s = 0; s < 3600; s++) kk = GiantOctopus.Advance(kk, 1, 1);
        TestProbe.Check("pasada la hora, un huevo nuevo", kk < 0.1f, $"k {kk:0.000}");
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Pulpo gigante: miembro del santuario (ciclo de vida, lecciones en orden, su jornada)");
        AnimalMember.Species S = GiantOctopus.Species;
        var baby = new AnimalMember(GiantOctopus.Id, 1, 10.5f);
        TestProbe.Check("bebé, joven, adulto; no vive 600 días",
            baby.StageAt(S, 12f).label.StartsWith("Bebé") && baby.StageAt(S, 110.5f).label.StartsWith("Joven") && baby.StageAt(S, 330.5f).label.StartsWith("Adulto") && !baby.AliveAt(S, 610.5f));
        TestProbe.Check("su especie se registra", AnimalMemberStore.Register(S));
        TestProbe.Check("la primera lección es el balbuceo; saltarse una no cuenta", baby.NextLesson(S) == "pul-balbuceo" && !baby.Learn(S, "pul-palabras"));
        TestProbe.Check("mientras aprende, a las 10 aprende", baby.SegmentAt(S, 10f).what == "aprender");
        var wise = new AnimalMember(GiantOctopus.Id, 2, 0f, GiantOctopusLessons.Ids);
        TestProbe.Check("cuando sabe todo, su jornada: guardia, alimentar, revisar, dormir",
            wise.KnowsAll(S) && wise.SegmentAt(S, 7f).what == "guardia" && wise.SegmentAt(S, 10f).what == "alimentar" && wise.SegmentAt(S, 14f).what == "revisar" && wise.SegmentAt(S, 22f).what == "dormir");
        int[] trees = new[] { 13f, 14f, 15f, 16.9f }.Select(h => GiantOctopus.TreeAt(h, 4)).ToArray();
        TestProbe.Check("las cuatro horas de revisar, repartidas entre los árboles", trees.SequenceEqual(new[] { 0, 1, 2, 3 }), string.Join(",", trees));
        TestProbe.End();
        yield return null;

        TestProbe.Begin("Pulpo gigante: lo que se le enseña (12 lecciones, cada una una misión de retos)");
        var areas = GiantOctopusLessons.All.Select(l => l.area).ToList();
        TestProbe.Check("12 lecciones con ids únicos", GiantOctopusLessons.All.Length == 12 && GiantOctopusLessons.Ids.Distinct().Count() == 12);
        TestProbe.Check("hablar, luego dibujar, luego su entrenamiento", areas.IndexOf("dibujar") > areas.LastIndexOf("hablar") && areas.IndexOf("entrenar") > areas.LastIndexOf("dibujar"));
        var bad = new List<string>();
        foreach (GiantOctopusLessons.Lesson l in GiantOctopusLessons.All)
        {
            ChoreTemplate t = l.Template;
            string v = t.Validate();
            if (l.source.Length <= 20 || l.wrong.Length < 2 || v.Length > 0 || t.exercises.Length != l.steps.Length) bad.Add($"{l.id}: {v}");
        }
        TestProbe.Check("cada una con su fuente, sus errores y un reto por paso", bad.Count == 0, string.Join(" · ", bad));
        TestProbe.End();
        yield return null;
    }
}
