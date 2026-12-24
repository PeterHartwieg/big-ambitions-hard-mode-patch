"""Builds SeasonsProbe.dll and writes before.json and after.json for the agent test rig's `flow run`.

The two runs differ only in HardModePatch.dll. Usage:
  python tools/SeasonsRig/make-flows.py --before OLD.dll --after NEW.dll --rlo REVIEWED_RLO.dll --alcware AlcwareSeasons.dll --out DIR
"""
import argparse, hashlib, json, subprocess
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
GAME, HARMONY = REPO/'build/game-dlls', REPO/'build/deps/0Harmony.dll'
REFS = ('mscorlib System System.Core netstandard BigAmbitions BigAmbitions.Items BigAmbitions.ModAPI DayNightCycle '
        'HGExtensions HGPlugins UnityEngine.CoreModule').split()


def build(out):
    sdk = subprocess.run(['dotnet', '--list-sdks'], capture_output=True, text=True, check=True).stdout.strip().splitlines()[-1]
    version, folder = sdk.split(' ', 1)
    dll = out/'SeasonsProbe.dll'
    subprocess.run(['dotnet', str(Path(folder.strip('[]'))/version/'Roslyn/bincore/csc.dll'), '-nologo', '-noconfig', '-nostdlib+',
                    '-target:library', '-langversion:9', '-deterministic+', f'-out:{dll}', *[f'-reference:{GAME/r}.dll' for r in REFS],
                    str(REPO/'tools/SeasonsRig/SeasonsProbe.cs')], check=True)
    return dll


def mod(path, source):
    source = Path(source).resolve()
    return {'path': path, 'source': source.as_posix(), 'sha256': hashlib.sha256(source.read_bytes()).hexdigest()}


def until(day, time, speed=30):
    return [{'call': 'time', 'args': {'run_until': {'day': day, 'time': time}, 'speed': speed}},
            {'wait_state': 'clock.paused', 'equals': True, 'timeout_s': 1800},
            {'expect': 'state', 'path': 'clock.time', 'equals': time}]


def shot():
    return [{'rig': {'op': 'capture', 'action': 'take'}}]


STEPS = [
    {'note': 'Day 3 of a 60-day year: RLO winter, Alcware on its own calendar spring. Rain shows as rain or as snow.'},
    {'call': 'time', 'args': {'pause': True}},
    {'rig': {'op': 'weather', 'action': 'set', 'type': 'rain'}},
    *until(3, '06:20', 1), *shot(),
    {'rig': {'op': 'weather', 'action': 'clear'}},
    {'note': 'Day 4: the probe switches the option off at 10:00 and on at 12:00.'},
    *until(4, '13:00'), *shot(),
    {'note': 'Last day of RLO winter, then a save and reload.'},
    *until(11, '12:00'), *shot(),
    {'call': 'save', 'args': {'name': 'FT seasons day 11'}},
    {'call': 'load', 'args': {'name': 'FT seasons day 11'}},
    {'wait_state': 'load.status', 'equals': 'done', 'timeout_s': 420},
    {'call': 'time', 'args': {'pause': True}},
    {'note': 'First day of RLO spring.'},
    *until(12, '08:00'), *shot(),
]

parser = argparse.ArgumentParser()
for name in ('before', 'after', 'rlo', 'alcware', 'out'):
    parser.add_argument('--'+name, required=True)
args = parser.parse_args()
out = Path(args.out).resolve()
out.mkdir(parents=True, exist_ok=True)
probe = build(out)
for name in ('before', 'after'):
    mods = [mod('AlcwareSeasons/AlcwareSeasons.dll', args.alcware), mod('HardModePatch/HardModePatch.dll', getattr(args, name)),
            mod('HardModePatch/Dependencies/0Harmony.dll', HARMONY), mod('RealLifeOverhaul/RealLifeOverhaul.dll', args.rlo),
            mod('SeasonsProbe/SeasonsProbe.dll', probe)]
    flow = {'name': 'seasons-'+name, 'checks': 'Alcware Seasons against RLO\'s calendar, '+name+' the patch',
            'needs': {'scene': 'city', 'save_prefix': 'FT'}, 'fixture': 'FT ft-f9 v1', 'mods': mods,
            'keep_installed': {'replace_packages': ['AlcwareSeasons', 'HardModePatch', 'RealLifeOverhaul', 'SeasonsProbe', 'HARTModPack', 'PersistentCity']},
            'steps': STEPS}
    (out/(name+'.json')).write_text(json.dumps(flow, indent=2)+'\n', encoding='utf-8')
print(out)
