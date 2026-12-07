#!/usr/bin/env python3
"""Microcosmos griegos (docs/microcosmos/microcosmos-grecia.md §Datos). Uso:
  python3 -I tools/codeship/grecia_extract.py <CodeShip>/src/modules/microcosmos/data /tmp/grecia.json
  python3 -I tools/codeship/grecia_emit.py /tmp/grecia.json  > datos (pegar al final de GreekMicrocosmos, CodeChallenges.Grecia.cs)"""
import re, json, sys
D = sys.argv[1]
def src(path): return open(f"{D}/{path}", encoding="utf-8").read()

def parse_value(s, i, env):
    """Parse a TS literal at s[i]: "str", `tpl`, [..], NAME("..") call, NAME.key. Returns (value, new_i)."""
    while s[i] in " \n\t,": i += 1
    c = s[i]
    if c == '"':
        j = i + 1; out = ""
        while s[j] != '"':
            if s[j] == '\\': out += s[j+1]; j += 2
            else: out += s[j]; j += 1
        return out, j + 1
    if c == '`':
        j = i + 1; out = ""
        while s[j] != '`':
            if s.startswith("${", j):
                k = j + 2; depth = 1; expr = ""
                while depth:
                    if s[k] == '{': depth += 1
                    elif s[k] == '}': depth -= 1
                    if depth: expr += s[k]
                    k += 1
                v, _ = parse_value(expr + " ", 0, env); out += v; j = k
            else: out += s[j]; j += 1
        return out, j + 1
    if c == '[':
        j = i + 1; arr = []
        while True:
            while s[j] in " \n\t,": j += 1
            if s[j] == ']': return arr, j + 1
            v, j = parse_value(s, j, env); arr.append(v)
    m = re.match(r"([A-Za-z_]+)\.([A-Za-z_]+)", s[i:])
    if m and m.group(1) in env and isinstance(env[m.group(1)], dict):
        return env[m.group(1)][m.group(2)], i + m.end()
    m = re.match(r"([A-Za-z_]+)\(", s[i:])
    if m:
        name = m.group(1); j = i + m.end(); args = []
        while True:
            while s[j] in " \n\t,": j += 1
            if s[j] == ')': break
            v, j = parse_value(s, j, env); args.append(v)
        return env[name](*args), j + 1
    raise ValueError(s[i:i+60])

def procs(text, env, fn="p", prefix=""):
    out = {}
    for m in re.finditer(r'\n\s+"?([a-z-]+)"?:\s*' + fn + r'\(', text):
        j = m.end(); args = []
        while True:
            while text[j] in " \n\t,": j += 1
            if text[j] == ')': break
            v, j = parse_value(text, j, env); args.append(v)
        out[m.group(1)] = args
    return out

def pregs(text, const):
    blk = text[text.index(f"const {const}") if f"const {const}" in text else text.index(f"export const {const}"):]
    blk = blk[:blk.index("\n};")]
    return {m.group(1): json.loads("[" + m.group(2) + "]") for m in re.finditer(r'"([a-z-]+)": \[(.*)\],', blk)}

def historia(text):
    blk = text[text.index("const HISTORIA"):]; blk = blk[:blk.index("\n];")]
    res = []
    for line in blk.split("\n"):
        m = re.search(r'id: "([^"]+)".*?at: "([^"]+)"(?:, reto: "([^"]+)")?, with: "([^"]+)", text: "([^"]+)"', line)
        if m: res.append(dict(id=m.group(1), at=m.group(2), reto=m.group(3), with_=m.group(4), text=m.group(5)))
    return res

env = {"R": lambda x: f"Platón, República {x}", "EN": lambda x: f"Aristóteles, Ética a Nicómaco {x}"}
ra = src("retos-academia.ts"); aca = src("academia.ts"); rep = src("republica.ts"); lic = src("liceo.ts"); dia = src("dialogos-academia.ts")
platon_blk = ra[ra.index("export const RETOS_PLATON"):ra.index("export const PREGUNTAS_ACADEMIA")]
A = {k: dict(title=v[1], intro=v[4], steps=v[5], wrong=v[6], source=v[7]) for k, v in procs(platon_blk, env).items()}
R = {k: dict(title=v[1], intro=v[4], steps=v[5], wrong=v[6], source=v[7]) for k, v in procs(rep[rep.index("const RETOS"):rep.index("const PREGUNTAS")], env).items()}
L = {k: dict(title=v[1], intro=v[3], steps=v[4], wrong=v[5], source=v[6]) for k, v in procs(lic[lic.index("const RETOS"):lic.index("const PREGUNTAS")], env).items()}
DI = {k: dict(title=v[1], intro=v[2], steps=v[3], wrong=v[4], source=v[5]) for k, v in procs(dia, env, fn="d").items()}
PA = pregs(ra, "PREGUNTAS_ACADEMIA"); PR = pregs(rep, "PREGUNTAS"); PL = pregs(lic, "PREGUNTAS")
for d, p in ((A, PA), (R, PR), (L, PL)):
    for k in d: d[k]["asks"] = p.get(k, [])
data = {"academia": {"retos": A, "historia": historia(aca)}, "republica": {"retos": R, "historia": historia(rep)},
        "liceo": {"retos": L, "historia": historia(lic)}, "dialogos": DI}
json.dump(data, open(sys.argv[2], "w"), ensure_ascii=False, indent=1)
print({k: (len(v["retos"]), len(v["historia"])) for k, v in data.items() if k != "dialogos"}, len(DI))
