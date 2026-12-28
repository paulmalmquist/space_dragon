"""A review aid for the continuous draft, not a canon validator."""
import argparse
from pathlib import Path
import re
import subprocess
from rotation import rotation
from pacing import pacing

ROOT = Path(__file__).resolve().parents[2]
NARRATIVE = 'docs/story/SPACE_DRAGON_FRONT_TO_BACK.md'
BEFORE = '44b31e696d6322df42d2e2967706c38a4afad938'
CURRENT = '39303514b819c75b7e6a87f884c535f44b5631ff'

# Each pair links concrete evidence. Other characters waving, another tunnel,
# a reference in the author's afterword, or a second mention of a prop won't do.
THREADS = {
    'store': ('Luna remembers the store', r'(?:checkout|cashier|banana).*let me do that for you', r'the store said that'),
    'alligator': ('The rematch needs a first fight', r'^(?!.*beaten before).*alligator.*(?:bonk|defeat|dizzy|rolled over|powered down)', r'alligator.*beaten before'),
    'wave': ('Maria promises Luke a lantern and a wave', r'will you wave', r'(?:maria|mom|mother).{0,55}(?:waved|waves|waving).{0,140}(?:luke|lantern|bend)|(?:luke|lantern).{0,140}(?:maria|mom).{0,45}wav(?:ed|ing|es)'),
    'crayon': ('The crayon inside the clock', r'clock had a crayon|crayon.*(?:in|inside) (?:it|the clock)', r'(?:remove[ds]?|took|takes|pulled|pulls|dropped|fell|never the).{0,32}crayon|crayon.{0,25}(?:out|fell|drops)'),
    'passenger': ('The sleepover towel', r'laundry basket.*towel', r'towel.*nest'),
    'bell': ('The twins trade for a bell', r'cookie.*silver bell', r'(?:out the bell|gave the bell).*nera'),
    'bridge': ('The last piece can be returned', r'took out the bridge', r'put the bridge back'),
    'ferro': ('Ferro keeps touching her ear', r'ferro touch(?:ed)? her ear', r'took the whisper off'),
    'brother': ('Morrow’s missing brother', r'younger brother.*never seen', r'younger brother.*(?:held him|turned him)'),
    'heartbeat': ('Lyla hears a second heartbeat', r'the dragon has a heartbeat', r'(?:seats|plates).*heartbeat.*ba-dum'),
    'earth': ('The last frame of the SOS', r'blue planet.*thin line of golden light', r'earth had been on the list'),
    'clock': ('The apparently stopped clock', r'clock.*second hand sped up', r'clock never stopped'),
    'room': ('The room you can visit', r'card is the living room', r'old living room.*archive.*walk out'),
    # The empty gold body (the Hollow) was retired on December 28 (SD-173). Morrow flees Viera
    # and is fought in person on Earth, so the thread is now his flight and the thread of gold.
    'flight': ('Morrow\'s flight to Earth', r'fled down the lanes', r'thread of gold'),
    # December 28 (SD-175): the dragon's gold is Morrow's own hold, so it outlasts the Heartnote
    # and comes off only when the family frees him after the blink.
    'stasis': ('The dragon\'s oldest hold', r'his never had', r'wants to be free\. and he wanted to'),
}

# An effect can recur without the incantation, as Florea does in Shelter.
SPELLS = {
    'Evigila': r'\bevigila\b',
    'Florea': r'\bflorea\b|dome of (?:living )?leaves',
    'Aurela': r'\baurela\b|pocket of calm air',
    'Calora': r'\bcalora\b|gentle warmth that wakes',
    'Stellume': r'\bstellume\b|a light that always shows the way home',
    'Domara': r'\bdomara\b|shield shaped like the house',
}
MOVES = {
    'Stealth': r'he crept along the dark shelves|luke.{0,50}(?:sneaked|snuck|stole past|crept|stealth)',
    'Unplug': r'^"unplugged it," said luna|luna.{0,60}(?:pulls? out the plug|unplugs|pulled the plug)\b',
    'Twin link and swap': r'talk without talking|swap(?:ped)? (?:with her sister|places)|trade[d]? places|heard her sister in her head',
    'Blade in use': r"(?:paul|dad)(?:'s|.{0,35}(?:swung|lifted|drew|parried with) (?:his|the)) blade",
    'Replay and rebuild': r'paul rebuilt|her archive.{0,240}rebuilt',
    'Dad and Luke fly': r'dad and luke flew|he and his dad flew|paul and luke flew',
    'Shield and scout': r'shield over the vent|his mother flew beside him with her shield|mother worked together.*shield',
    'Goo and lift': r'goo the clapper.*beams|nest out of goo.*beams',
    'Water rope': r'rope of living water|water rope',
    'Lane Wings': r'lane wings|blinking on his new wings',
    'Gale glide': r'kite.glid',
    'Tow-line': r'tow.line of light|(?:dragon|they) (?:tugged|towed) the (?:ships|sleeping)',
}

# Mark only the specific detail checked, not an entire direction as absent.
DIRECTIONS = [
    ('SD-091','Tunnel Run · BOOKMARKED',r'(?:dad|paul).{0,90}(?:barrel.roll|eject|launch(?:ed|es)? out of the dragon)',
     'Look for Dad leaving a dragon that cannot fit. A trench flown together is a different beat.'),
    ('SD-149','Blade duel · proposed trial',r'(?:paul|dad|blade).{0,140}(?:parr(?:y|ied|ies)|riposte|duel)',
     'A blade appears, but does Dad get a duel? The owner requested a test environment, not a new canon scene.'),
    ('SD-134','Speaker at the time reveal · OPEN',r'(?:morrow (?:said|asked)|asked morrow).{0,180}(?:same day|thirty years)|same day here.{0,50}(?:asked|said) morrow',
     'The question survives. The draft credits the Hollow. The owner named Morrow. Leave that choice open.'),
    ('SD-141','Instant swap',r'(?:trade|swap) places','Find an actual exchange, not just a shared thought.'),
    ('SD-142','Bag supplies',r'bag.*(?:juice box|brave sticker|orange slice)','Check for a concrete boost.'),
    ('SD-143','Unplug discovery',r'^"unplugged it," said luna','Check for the accidental discovery.'),
    ('SD-144','Galley crafting',r'galley.*tide toffee','Look for a recipe using a gathered ingredient.'),
    ('SD-145','A child names the dragon',r'space dragon,?[" ]+said (?:lyla|luna|luke)','Check the naming scene.'),
    ('SD-120','Earth is on the list',r'earth had been on the list','Check the last SOS frame.'),
    ('SD-123','Multiple endings',r'the long way\.', 'Look for the second ending.'),
]


def clean(line):
    return line.lower().replace('*','').replace('’',"'").replace('“','"').replace('”','"')


def check(text):
    scenes = {}
    scene = None
    lines = {}
    for n, raw in enumerate(text.splitlines(),1):
        if raw.startswith('## What it all adds up to') or raw.startswith('## Still being decided'):
            break
        if raw.startswith('## Prologue'):
            scene = raw
        if not scene:
            continue
        if raw.startswith('##'):
            scene = raw.lstrip('# ')
        elif raw.strip():
            lines[n] = clean(raw)
            scenes[n] = scene
    if not lines:
        raise ValueError('No story body. Check the prologue heading.')

    def find(pattern):
        match = re.compile(pattern).search
        return [n for n,s in lines.items() if match(s)]

    def loc(n):
        return f'{scenes[n]} L{n}' if n else '—'

    issues = set()
    out = ['# Story threads', '', 'Numbers point into the continuous story. Each match points to a passage worth checking.', '',
           '| Thread | Setup | Return | Check |','|---|---|---|---|']
    for key,(name,start,end) in THREADS.items():
        starts, ends = find(start), find(end)
        a = next(iter(starts),None)
        b = next(iter(ends),None)
        if b and (not a or b <= a):
            note = 'No earlier setup'
        elif a and not b:
            note = 'No later payoff'
        elif not a:
            note = 'Both missing'
        else:
            note = 'Linked'
        if note != 'Linked':
            issues.add(key)
        out.append(f'| {name} | {loc(a)} | {loc(b)} | {note} |')

    out.extend(['','## Directions to compare with the inbox',''])
    for key, name, pattern, reason in DIRECTIONS:
        if not find(pattern):
            issues.add(key)
            out.append(f'- {key} · {name}. {reason}')
    morning = find(r'in the morning.*saw them off')
    evening = find(r'same evening they.d left')
    if morning and evening:
        issues.add('departure')
        out.append(f'- Departure continuity. {loc(morning[0])} says morning. {loc(evening[-1])} remembers leaving at dusk. Decide whether the mismatch is a clue.')
    out.extend(['','## One scene only',''])
    for kind, patterns in [('Spell',SPELLS),('Move',MOVES)]:
        for name,pattern in patterns.items():
            hits = find(pattern)
            if len({scenes[h] for h in hits})<=1:
                issues.add(f'{kind}:{name}')
                out.append(f'- {kind} · {name} — '+(loc(hits[0]) if hits else 'No scene found'))
    leads, gaps = rotation(text)
    issues.update(gaps)
    out.extend(['',leads,'',pacing(text),'',
        'Evidence rules are in check.py. One scene means one heading, even if the move is mentioned twice. '
        'The introduction and closing commentary cannot pay off a thread. Identifying a job, an object or a spell by another name may require a new pattern. '
        'The direction list samples explicit requests. It cannot infer every author intention.'])
    return '\n'.join(out), issues


def read(path, ref):
    if path:
        return Path(path).read_text(encoding='utf-8')
    return subprocess.check_output(['git','show',ref+':'+NARRATIVE],cwd=ROOT).decode('utf-8')


def verify(old,new):
    expected = {'wave','crayon','SD-091','missing:Hatchery:Luke','missing:Forge:Luna',
                'Move:Twin link and swap','Move:Stealth','Move:Unplug'}
    spells = {'Spell:'+word for word in ('Aurela','Calora','Stellume','Domara')}
    for label, draft, historical in [('44b31e6',old,True),('3930351',new,False)]:
        report, found = check(draft)
        assert (expected|spells) <= found, (label,(expected|spells)-found)
        assert {k for k in found if k.startswith('Spell:')} == spells
        assert (found & {'store','alligator'}) == ({'store','alligator'} if historical else set())
        assert not (found & (set(THREADS)-{'wave','crayon','store','alligator'})), found
        assert 'Take the approved route' in report and 'Lantern Rock' in report
        assert report == check(draft)[0]
    # Negative controls. A later quote cannot set up an earlier memory. Reuse
    # in a new scene should clear a flag without changing the checker.
    block = next(line for line in new.splitlines() if 'self-checkout' in line)
    moved = new.replace(block,'').replace('### The Gravel Run','### The Gravel Run\n'+block)
    assert 'store' in check(moved)[1]
    repaired = new.replace('### The last fight','### The last fight\nMaria waved to Luke past the bend. Lyla took the crayon out. Maria cast Aurela.')
    assert not {'wave','crayon','Spell:Aurela'} & check(repaired)[1]
    switched = new.replace('Lyla led the last mission on the Hatchery','Luke led the last mission on the Hatchery').replace('Paul led the fourth mission','Luna led the fourth mission')
    assert not {'missing:Hatchery:Luke','missing:Forge:Luna'} & check(switched)[1]
    print('PASS historical and corrected drafts, order, reuse and payoff mutations')


if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--story',type=Path)
    parser.add_argument('--test',action='store_true')
    parser.add_argument('--old',type=Path)
    parser.add_argument('--current',type=Path)
    args=parser.parse_args()
    if args.test:
        verify(read(args.old,BEFORE),read(args.current,CURRENT))
    else:
        print(check(read(args.story or ROOT/NARRATIVE,None))[0])
