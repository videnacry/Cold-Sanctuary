using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PRUEBA DE LOS INSECTO-HUMANOS ERGUIDOS (grupo 165; lote M8, docs/sistemas/insecto-humanos-erguidos.md; la de CodeShip,
/// insecto-humano.test.ts). Lógica pura, sin escena:
///  1. Los 17 insectos de la nave tienen su insecto-humano: un árbol con dos pies (el 3.er par) y cuatro manos de tres dedos y pulgar.
///  2. De pie, solo los pies tocan el suelo y el centro de masa cae sobre ellos.
///  3. Las 16 tareas tienen fuente; en todas y a lo largo del tiempo, ningún giro sale de su rango y lo más bajo queda a ras.
///  4. De pie (Tadasana, Virabhadrasana, coger, señalar…) el centro de masa cae sobre lo que apoya.
///  5. Vrksasana sobre el pie izquierdo con el derecho en alto; Virabhadrasana con los dos pies pisando; Balasana con rodillas y manos en el suelo y la cabeza baja.
///  6. Andar avanza sin resbalar a 0,4–1,2 estaturas por segundo; el asiento queda por debajo de la cadera.
///  7. En escena: lo que coge erguido pasa de una mano a otra al bajar a seis patas y al volver a erguirse (uno solo).
/// </summary>
public class InsectHumanTest : MonoBehaviour, ITestUnit
{
    public int Group => 165;
    public bool ParallelSafe => true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<InsectHumanTest>() == null) tr.gameObject.AddComponent<InsectHumanTest>();
    }

    public IEnumerator Run()
    {
        TestProbe.Begin("Insecto-humanos erguidos: dos piernas, cuatro brazos con mano y sus tareas de yoga y jornada");
        Checks((name, ok) => TestProbe.Check(name, ok));
        yield return null;

        // 7. En escena: un vecino hormiga erguido coge una cuchara; baja a seis patas y vuelve a erguirse sin perderla ni duplicarla.
        var host = new GameObject("PruebaInsectoHumano");
        host.transform.position = new Vector3(0f, -500f, 0f);
        CubeInsect ci = CubeInsect.DressFolk(host, "Ant", 1.7f, "Prueba");
        for (int i = 0; i < 4; i++) yield return null;
        var form = host.GetComponent<InsectHumanForm>();
        TestProbe.Check("el vecino hormiga se ve erguido como insecto-humano", form != null && form.Shown && form.Figure != null);
        ActivityKit.Hold(host, true, ActivityKit.Prop.Spoon);
        TestProbe.Check("erguido, la cuchara va a la mano de la figura", ActivityKit.Held(host, true) == ActivityKit.Prop.Spoon && form != null && form.Figure != null && ActivityKit.Hand(host, true).IsChildOf(form.Figure.transform));
        ci.PoseNow(false);
        for (int i = 0; i < 3; i++) yield return null;
        TestProbe.Check("a seis patas, la cuchara pasa a la mano del cuerpo de cubos", form != null && !form.Shown && ActivityKit.Held(host, true) == ActivityKit.Prop.Spoon && Count(host) == 1);
        ci.PoseNow(true);
        for (int i = 0; i < 3; i++) yield return null;
        TestProbe.Check("erguido otra vez, sigue en la mano de la figura y una sola", form != null && form.Shown && ActivityKit.Held(host, true) == ActivityKit.Prop.Spoon && Count(host) == 1);
        Destroy(host);
        TestProbe.End();
    }

    static readonly float[] Times = { 0.4f, 1.3f, 2.7f, 4.1f, 8f, 11.5f, 15.2f };

    /// <summary>Las comprobaciones (también se pueden correr fuera de Unity).</summary>
    public static void Checks(Action<string, bool> check)
    {
        var hs = MorphLibrary.Humanoids;
        int insects = 0;
        foreach (var s in MorphLibrary.All) if (s.plan == "insecto") insects++;
        check($"cada insecto de la nave tiene su insecto-humano ({hs.Count} de {insects})", hs.Count == insects && insects == 17);

        bool tree = true, limbs = true, stand = true, ranges = true, ground = true, balance = true, tasksSourced = true;
        bool vrk = true, vira = true, bala = true, walk = true, seat = true;
        var why = new List<string>();
        void No(ref bool flag, string m) { if (flag) why.Add(m); flag = false; }

        foreach (var t in MorphHumanoid.Tasks) if (t.source.text == null || t.source.text.Length < 6) No(ref tasksSourced, t.id);
        int yoga = 0; foreach (var t in MorphHumanoid.Tasks) if (t.IsYoga) yoga++;

        foreach (var h in hs)
        {
            // 1. Un árbol (los padres antes que los hijos) con dos pies y cuatro manos de tres dedos y pulgar.
            var seen = new HashSet<string>(); int roots = 0;
            foreach (var b in h.skeleton) { if (b.parent == null) roots++; else if (!seen.Contains(b.parent)) No(ref tree, $"{h.id}: {b.id} antes que {b.parent}"); seen.Add(b.id); }
            if (roots != 1) No(ref tree, $"{h.id}: {roots} raíces");
            int feet = 0, hands = 0, fingers = 0;
            foreach (var b in h.skeleton) { if (b.role == "pie") feet++; if (b.role == "mano") hands++; if (b.role == "dedo") fingers++; }
            if (feet != 2 || hands != 4 || fingers != 4 * (MorphHumanoid.Fingers + 1) * 2) No(ref limbs, $"{h.id}: {feet} pies, {hands} manos, {fingers} falanges");
            var legFemur = h.Bone("pata-2-der-femur"); var armFemur = h.Bone("pata-1-der-femur");
            if (legFemur == null || armFemur == null || legFemur.size.x <= armFemur.size.x) No(ref limbs, $"{h.id}: la pierna no es más gruesa que el brazo");

            // 2. De pie: solo los pies y el centro de masa sobre ellos.
            var rest = MorphKinematics.WorldBlocks(h.skeleton, MorphKinematics.Frames(h.skeleton));
            var sp = MorphHumanoid.Support(rest);
            foreach (string id in sp.ids) if (!id.StartsWith("pata-2-")) No(ref stand, $"{h.id}: toca el suelo {id}");
            if (!Over(MorphKinematics.CenterOfMass(rest), sp, 0.01f)) No(ref stand, $"{h.id}: centro de masa fuera de los pies");

            // 3. y 4. Cada tarea en el tiempo: dentro del rango, a ras del suelo y, de pie, en equilibrio.
            foreach (var t in MorphHumanoid.Tasks)
                foreach (float tt in Times)
                {
                    var p = MorphHumanoid.Pose(h, t.id, tt);
                    foreach (var kv in p.rot)
                    {
                        var b = h.Bone(kv.Key); Vector3 d = kv.Value;
                        if (b == null || !b.hasRange || float.IsNaN(d.x + d.y + d.z) || d.x < b.rangeMin.x - 1e-4f || d.x > b.rangeMax.x + 1e-4f || d.y < b.rangeMin.y - 1e-4f || d.y > b.rangeMax.y + 1e-4f || d.z < b.rangeMin.z - 1e-4f || d.z > b.rangeMax.z + 1e-4f)
                            No(ref ranges, $"{h.id} {t.id} {tt}: {kv.Key}");
                    }
                    var bs = MorphHumanoid.Blocks(h, p);
                    if (t.support != "aire" && Mathf.Abs(MorphKinematics.Ground(bs)) > 1e-3f) No(ref ground, $"{h.id} {t.id} {tt}: suelo {MorphKinematics.Ground(bs):0.0000}");
                    if (tt == 8f && (t.support == "dos" || t.support == "izq" || t.support == "der") && !Over(MorphKinematics.CenterOfMass(bs), MorphHumanoid.Support(bs), 0.02f))
                        No(ref balance, $"{h.id} {t.id}: centro de masa fuera");
                }

            // 5. Las asanas.
            {
                var p = MorphHumanoid.Pose(h, "vrksasana", 8f);
                var bs = MorphHumanoid.Blocks(h, p);
                foreach (string id in MorphHumanoid.Support(bs).ids) if (!id.Contains("izq")) No(ref vrk, $"{h.id}: apoya {id}");
                var mk = MorphKinematics.Frames(h.skeleton, p.rot, p.y, p.pitch, p.roll);
                if (mk[MorphHumanoid.Foot(1)].p.y <= mk[MorphHumanoid.Hip(-1)].p.y * 0.3f) No(ref vrk, $"{h.id}: el pie derecho no sube");
                foreach (int s in new[] { -1, 1 }) if (mk[MorphHumanoid.Hand(0, s)].p.y <= mk["cabeza"].p.y) No(ref vrk, $"{h.id}: brazos de arriba bajo la cabeza");
            }
            {
                var p = MorphHumanoid.Pose(h, "virabhadrasana-1", 8f);
                var mk = MorphKinematics.Frames(h.skeleton, p.rot, p.y, p.pitch, p.roll);
                Vector3 d = mk[MorphHumanoid.Foot(1)].p, i = mk[MorphHumanoid.Foot(-1)].p;
                if (d.z - i.z <= 0.3f * MorphHumanoid.Stature(h) || Mathf.Abs(d.y - i.y) >= 0.02f) No(ref vira, $"{h.id}: pies {d.z - i.z:0.00} y {d.y - i.y:0.000}");
            }
            {
                var p = MorphHumanoid.Pose(h, "balasana", 8f);
                float st = MorphHumanoid.Stature(h);
                var ids = MorphHumanoid.Support(MorphHumanoid.Blocks(h, p), 0.06f * st).ids;   // como CodeShip: a 6 % de la estatura
                bool knee = false, hand = false;
                foreach (string id in ids) { if (id.StartsWith("pata-2-") && (id.EndsWith("-tibia") || id.EndsWith("-tarso") || id.EndsWith("-unas"))) knee = true; if (id.StartsWith("pata-0-") || id.StartsWith("pata-1-")) hand = true; }
                float head = MorphKinematics.Frames(h.skeleton, p.rot, p.y, p.pitch, p.roll)["cabeza"].p.y;
                if (!knee || !hand || head >= 0.5f * st) No(ref bala, $"{h.id}: rodillas {knee}, manos {hand}, cabeza {head / st:0.00}");
            }

            // 6. Andar sin resbalar; el asiento bajo la cadera.
            float stature = MorphHumanoid.Stature(h), v = MorphHumanoid.WalkSpeed(h) / stature;
            if (v < 0.4f || v > 1.2f) No(ref walk, $"{h.id}: {v:0.00} estaturas/s");
            var hip = MorphKinematics.Frames(h.skeleton)[MorphHumanoid.Hip(1)].p.y;
            float seatY = MorphHumanoid.Seat(h).x;
            if (seatY <= 0f || seatY >= hip) No(ref seat, $"{h.id}: asiento {seatY:0.00} y cadera {hip:0.00}");
        }

        check("cada esqueleto es un árbol", tree);
        check("dos pies (el 3.er par, más gruesos) y cuatro manos de tres dedos y pulgar", limbs);
        check("de pie, solo los pies tocan el suelo y el centro de masa cae sobre ellos", stand);
        check($"las {MorphHumanoid.Tasks.Count} tareas tienen fuente ({yoga} de yoga)", tasksSourced && MorphHumanoid.Tasks.Count == 16 && yoga == 9);
        check("en cada tarea y a lo largo del tiempo, ningún giro sale de su rango", ranges);
        check("y lo más bajo queda a ras del suelo (salvo al volar)", ground);
        check("de pie, el centro de masa cae sobre lo que apoya", balance);
        check("Vrksasana: sobre el pie izquierdo, el derecho en alto y los brazos de arriba sobre la cabeza", vrk);
        check("Virabhadrasana I: un pie delante y otro detrás, los dos pisando", vira);
        check("Balasana: rodillas y manos en el suelo, la cabeza baja", bala);
        check("andar erguido avanza a 0,4–1,2 estaturas por segundo", walk);
        check("sentado, el asiento queda bajo la cadera", seat);
        check("la asana se toma en 3 s, se sostiene 16 y se deshace", MorphHumanoid.InAsana(0f) == 0f && MorphHumanoid.InAsana(8f) == 1f && MorphHumanoid.InAsana(18f) == 1f && MorphHumanoid.InAsana(22f) < 1e-4f);
        foreach (string w in why) Debug.LogWarning("[TEST] InsectoHumano: " + w);
    }

    static int Count(GameObject g) { int n = 0; foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Utensilio_")) n++; return n; }

    static bool Over(Vector3 cm, (HashSet<string> ids, Vector2 x, Vector2 z) p, float tol)
        => cm.x >= p.x.x - tol && cm.x <= p.x.y + tol && cm.z >= p.z.x - tol && cm.z <= p.z.y + tol;
}
