#!/usr/bin/env python3
"""Microcosmos griegos (docs/microcosmos/microcosmos-grecia.md §Datos). Uso:
  python3 -I tools/codeship/grecia_extract.py <CodeShip>/src/modules/microcosmos/data /tmp/grecia.json
  python3 -I tools/codeship/grecia_emit.py /tmp/grecia.json  > datos (pegar al final de GreekMicrocosmos, CodeChallenges.Grecia.cs)"""
import json, sys
d = json.load(open(sys.argv[1]))
def s(x): return '"' + x.replace("\\", "\\\\").replace('"', '\\"') + '"'
def arr(a): return "new[] { " + ", ".join(s(x) for x in a) + " }"
LABEL = {
 "academia": {"puerta": "Puerta de la Academia (fin del Dromos)", "palestra-patio": "Patio de la palestra de la Academia", "casa-cocina": "Cocina de la casa de Platón",
   "exedra": "Exedra bajo los plátanos", "huerto": "Huerto de Platón", "museo": "Museo de las Musas", "casa-patio": "Patio de la casa de Platón"},
 "republica": {"redil": "Redil de las manadas", "mercado": "Mercado del ágora", "templo": "Templo de Apolo", "cuartel-syssition": "Mesa común del campamento (syssition)",
   "musica": "Escuela de música", "gimnasio-patio": "Patio del gimnasio de Calípolis", "crianza-lactancia": "Sala de las nodrizas (crianza común)", "cueva-fondo": "Fondo de la caverna",
   "consejo-sala": "Sala del consejo de los gobernantes"},
 "liceo": {"peripato": "El perípato", "palestra-patio": "Patio de la palestra del Liceo", "pista": "Pista del Liceo", "jardin": "Jardín del Liceo", "museo": "Mouseion del Liceo",
   "biblioteca": "Biblioteca de Aristóteles", "casa-cocina": "Cocina de la casa junto al jardín", "casa-andron": "Andrón de la casa junto al jardín", "arboleda": "Arboleda de plátanos junto al Iliso"},
}
SCENE = {"academia": "Academia", "republica": "Republica", "liceo": "Liceo"}
PARTNER = {"platon": "Platón", "aristoteles": "Aristóteles"}
DIAL = ["aristoteles", "espeusipo", "filipo", "axiotea"]
DNAME = {"aristoteles": "Aristóteles", "espeusipo": "Espeusipo", "filipo": "Filipo de Opunte", "axiotea": "Axiotea de Fliunte"}
o = []
o.append("    // ── DATOS GENERADOS de CodeShip (integracion @ 85f426f: src/modules/microcosmos/data/{retos-academia,republica,liceo,dialogos-academia}.ts).")
o.append("    //    Se regeneran con el script del doc docs/microcosmos/microcosmos-grecia.md §Datos; no editar a mano lo que viene de allí.")
for k in ("academia", "republica", "liceo"):
    o.append(f"    static readonly Reto[] Retos{SCENE[k]} =\n    {{")
    for rid, r in d[k]["retos"].items():
        o.append(f"        new Reto({s(rid)}, {s(r['title'])}, {s(r['intro'])},\n            {arr(r['steps'])},\n            {arr(r['wrong'])},\n            {arr(r['asks'])},\n            {s(r['source'])}),")
    o.append("    };")
    o.append(f"    static readonly Paso[] Pasos{SCENE[k]} =\n    {{")
    for p in d[k]["historia"]:
        o.append(f"        new Paso({s(p['id'])}, {s(LABEL[k][p['at']])}, {s(p['reto'] or '')}, {s(PARTNER[p['with_']])}, {s(p['text'])}),")
    o.append("    };")
o.append("    /// <summary>Los diálogos de la Academia que van en su historia (dialogos-academia.ts): con quién y lo que se ordena.</summary>")
o.append("    public static readonly Dialogo[] DialogosAcademia =\n    {")
for pid in DIAL:
    r = d["dialogos"][pid]
    o.append(f"        new Dialogo({s(DNAME[pid])}, {s('dialogo-' + pid)}, {s(r['title'])}, {s(r['intro'])},\n            {arr(r['steps'])},\n            {arr(r['wrong'])},\n            {s(r['source'])}),")
o.append("    };")
print("\n".join(o))
