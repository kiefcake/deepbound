#!/usr/bin/env python3
"""The regression run: source audit, then the headless host + client smoke test, judged strictly.

    python tools/run_tests.py                       # against Builds/Deepbound
    python tools/run_tests.py --build Builds/DeepboundNext

A check that quietly did not run is a failure too: REQUIRED names every check that must appear in every run. Checks
that depend on what the floor's seed rolled are in SEED_DEPENDENT and are reported as skipped instead.
"""
import argparse, os, re, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ap = argparse.ArgumentParser()
ap.add_argument('--build', default=os.path.join(ROOT, 'Builds', 'Deepbound'))
ap.add_argument('--port', default='7791')
ap.add_argument('--tag', default='', help='added to the log names, so two runs of one build can go side by side on two ports')
ap.add_argument('--seed', help="replay the first floor of an earlier run (its seed is in that run's host log)")
args = ap.parse_args()
build = os.path.abspath(args.build)

REQUIRED = [
    'beggar blown up', 'no overlaps', 'combos', 'elite ward',
    'range target rails', 'knife board solid', 'tally goods stall', 'bartender cut off', 'fishing reel', 'tent and pond solid', 'torch set down',
    'camp folk rounds', 'trade follows the person', 'folk hold still', 'npc dialogue', 'quests', 'quest progress', 'quests on the floor', 'bone reels pot', 'skull poker', 'floor registers', 'dungeon interactables', 'camp memory', 'puzzle rooms', 'camp pastimes', 'camp weather', 'bell peal', 'arm wrestling', 'old wick', 'tavern regular', 'knight counter', 'rogue duelist and dash', 'rogue step window', 'workstations', 'build choices', 'enemy entrances', 'room eruption', 'stat draught', 'mechanic rooms', 'pillory yard', 'ore cart crush', 'bloodwell altar', 'clockwork blades', 'floodgate drain', 'gibbet cage drop', 'alchemist mix', 'ghoul kennel', 'ossuary lift', 'bell of warding', 'scrying pool', 'boss dash', 'vit regeneration', 'spawn telegraph', 'boss repulse', 'swarm by act', 'breach patrol', 'soul rift', 'spike jam', 'cellar vault', 'build identity', 'path triads', 'gilded skull', 'relic set down', 'boss swing locked', 'debuff foes', 'expanding rings', 'reduced models', 'party on the floor', 'straight fronts', 'punish the opening', 'hearth brazier', 'expedition remains', 'boss one-hit cap', 'act openers', 'mother marrow threads', 'lantern fisher flushed', 'lantern fisher lights out', 'twice-crowned as one', 'mirror nun shattered', 'cinder pit', 'boss desperation', 'reliquary cases', 'vharoth kindling', 'vharoth bellows', 'verticality', 'mantle', 'no wall climbing', 'formations', 'hearing', 'noise draws the dead', 'unaware opener', 'swing turns', 'endless descent', 'endless laps', 'dilute vials', 'ranger deadeye', 'convergence', 'emberbound', 'cleric benediction and dawnbreak', 'perfect dodge', 'vial per stack', 'expunge', 'patient zero', 'festering blight', 'reborn in flame', 'cinder crown', 'relic crucible', 'plague censer', 'pet perks', 'new pets', 'model library', 'feat unlocks', 'inscriptions', 'unstuck', 'arena devices placed', 'arena shifts', 'rank choices', 'ability rank', 'ultimate rank', 'ultimate upgrade', 'auto forge', 'mythic relics', 'mage paths',
    'fire logs', 'camp props clear', 'revive grace and tent roof', 'boss chain and crush', 'water ways', 'door spawns clear', 'gate lockpick', 'deadfall', 'battle pit layout', 'undervault layout', 'annex rooms', 'slime splits', 'banner bearer', 'flagellant rage', 'splitter splits', 'lanternwight light', 'lanternwight relight', 'chain warden reel', 'stalker hunts', 'stalker retreats', 'pressure vault', 'ceiling lurker', 'molten floors', 'rubble placement', 'devils', 'sundered and confused', 'rubble walls', 'powder barrel carry', 'still player reached', 'packs hold two targets', 'enemy dodges', 'enemies leave danger', 'ranged keep distance', 'retreat to healer', 'brute hurls barrel', 'elite rally', 'throwables', 'crumbling floor', 'sinkhole layout', 'layout plans', 'room shapes', 'chasm fall', 'class reworks', 'proving path', 'guide and bestiary fill in', 'damage sheet', 'wisdom and wyrm aim', 'counter kept from ticks', 'boss models', 'boss weak points', 'folk cannot be struck',
    'ui scale', 'ui space', 'options lists', 'wardrobe tabs', 'traps ignore dodge', 'trip wires', 'every sound recorded', 'enemy outlines', 'special tell glyph', 'party numbers', 'trap numbers', 'trap spacing', 'minimap layout', 'heirloom', 'locked coffer', 'curios', 'relic triptych', 'mirror shard', 'chalk of passage', 'enemy senses', 'resting foes',
    'pad Knight', 'pad Mage', 'pad Cleric', 'pad Rogue', 'pad Ranger', 'pad Flagellant', 'pad PlagueDoctor', 'pad Gaoler',
    'bot hands Knight', 'bot hands Mage', 'bot hands Cleric', 'bot hands Rogue', 'bot hands Ranger', 'bot hands Flagellant', 'bot hands PlagueDoctor', 'bot hands Gaoler',
    'cleared floor picks you up', 'trap beat', 'ranger snare', 'bow arms settle', 'spike plate', 'tidal wave', 'party rescale', 'tavern mead', 'tavern band', 'tavern songs', 'omen choices', 'blood moon pools', 'famine hunger', 'glass bones shatter', 'avarice hoards', 'emote wheel', 'give wheel', 'panoply armour', 'enemy sizes', 'pet fetch', 'crafting', 'crafted tools', 'legacy boons', 'heirloom', 'purge and plague crash',
    'boss repositions', 'boss afflictions', 'boss role mechanics', 'boss arena gimmicks', 'unsung crescent', 'gaoler turnkey', 'gaoler lash', 'gaoler grapnel', 'gaoler hook', 'gaoler shackle', 'gaoler gallows', 'gaoler oubliette', 'gaoler pit drop',
    'flooded pit landing', 'descent arrival', 'under runes',
    'martyr thorns no loop', 'relic procs indirect', 'shield layers', 'wellspring potion', 'sigil melt waits for ultimate', 'crucible spares mythics', 'brimming cast',
    'vault trickle budget',
    'lanternwight dies dark', 'chain warden counters', 'stalker grab tell',
    'elite rolls', 'spawn picks', 'spawn shares', 'network ids', 'disable gap', 'plaguebearer retch', 'hag briar snare', 'wraith wail chills', 'pattern spiral', 'pattern gate', 'pattern hollow', 'pattern seekers', 'pattern needles', 'pattern skim', 'silence locks abilities', 'minimap zoom', 'class from brann', 'removed relics never roll', 'unknown saved relic ignored',
    'room core', 'seize body motion', 'grab drag break', 'pin freed by ally', 'hunts the isolated', 'heirloom confirm', 'weapon rack', 'weapon attacks', 'relic packing', 'new relics', 'healing done', 'map ink', 'pack replace', 'worn items',
]
SEED_DEPENDENT = ['ambush', 'ambush gates lift', 'ambush gates both sides', 'secret wall melee', 'storm hits props', 'wall breach']
MIN_PASSES = 195

fails = []
if subprocess.call([sys.executable, os.path.join(ROOT, 'tools', 'audit.py')]) != 0:
    fails.append('source audit')


def broken_sequence(log):
    try:
        text = open(log, encoding='utf-8', errors='replace').read()
    except OSError:
        return False
    return re.search(r'^\w*Exception.*\n(?:  at .*\n)*?  at Deepbound\.Networking\.SmokeTest\+<', text, re.M) is not None


exe = os.path.join(build, 'Deepbound.exe')
host_log, client_log = os.path.join(build, f'host{args.tag}.log'), os.path.join(build, f'client{args.tag}.log')
common = ['-batchmode', '-nographics', '-port', args.port]
host = subprocess.Popen([exe] + common + ['-host', '-smoketest', '40', '-logFile', host_log] + (['-smokeseed', args.seed] if args.seed else []))
time.sleep(4)
client = subprocess.Popen([exe] + common + ['-client', '-smoketest', '34', '-logFile', client_log])
try:
    # Counted in polls, not clock time, so a PC that sleeps mid-run does not use up the limit.
    polls = 0
    while host.poll() is None:
        if polls >= 400:
            raise subprocess.TimeoutExpired(host.args, 1200)
        polls += 1
        time.sleep(3)
        # An exception inside a check ends the sequence, and the host would then idle until its watchdog.
        if broken_sequence(host_log):
            fails.append('an exception stopped the sequence')
            time.sleep(2)
            for p in (host, client):
                if p.poll() is None:
                    p.terminate()
    client.wait(timeout=60)
except subprocess.TimeoutExpired:
    fails.append('the smoke test did not finish in time')
    for p in (host, client):
        if p.poll() is None:
            p.terminate()

host_text = open(host_log, encoding='utf-8', errors='replace').read()
client_text = open(client_log, encoding='utf-8', errors='replace').read()
passed = re.findall(r'\[Smoke\] PASS ([^:]+):', host_text)
for who, text in (('host', host_text), ('client', client_text)):
    for line in re.findall(r'\[Smoke\] FAIL .*', text):
        fails.append(f'{who}: {line[13:300]}')
    n = len(re.findall(r'^\w*Exception', text, re.M))
    if n:
        fails.append(f'{who}: {n} exception(s) in the log')
    if '[Sfx] no recording' in text:
        fails.append(f'{who}: a sound had no recording')
for name in REQUIRED:
    if name not in passed and f'FAIL {name}:' not in host_text:
        fails.append(f'check never ran: {name}')
if len(passed) < MIN_PASSES:
    fails.append(f'only {len(passed)} host checks passed (expected at least {MIN_PASSES}): the run stopped early?')
skipped = [n for n in SEED_DEPENDENT if n not in passed and f'FAIL {n}:' not in host_text]

for f in fails:
    print('FAIL ' + f)
if skipped:
    print('skipped by this seed: ' + ', '.join(skipped))
client_passes = len(re.findall(r'\[Smoke\] PASS', client_text))
print(f'{len(passed)} host + {client_passes} client checks passed, {len(fails)} failure(s)')
sys.exit(1 if fails else 0)
