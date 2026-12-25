"""First Contact 01. Original modal, FM and filtered-noise sound effects. No samples."""
import numpy as np
from scipy import signal

from baseline import CUES, RATE

SR = 48000
TAU = 2 * np.pi
# Full-scale RMS before ContactSound's master. Use headroom for event overlap.
RMS = dict(Room=.011, Yard=.013, Signal=.051, Impact=.090, Near=.031, Open=.070,
           Scan=.033, Floor=.024, Grass=.022, Block=.030, FirstNote=.055)


def frames(t):
    return int(t * SR + .5)


def band(x, lo, hi):
    return signal.sosfilt(signal.butter(2, [lo, hi], 'bandpass', fs=SR, output='sos'), x)


def rms(x):
    return np.sqrt(np.mean(x * x))


def shape(t, rise, fall):
    return -np.expm1(-t / rise) * np.exp(-t / fall)


def pitch(t, hz, down=0, relaxation=.012):
    # Decaying frequency offset in Hz, integrated to phase in radians.
    return TAU * (hz * t - down * relaxation * np.expm1(-t / relaxation))


def render(key, seed=274):
    rng = np.random.default_rng(seed + 17 * list(CUES).index(key))
    length = CUES[key]
    loop = key in ('Room', 'Yard')
    x = np.zeros(frames(length + (.45 if loop else 0)))

    def add(at, span, wave):
        start = frames(at)
        chunk = x[start:start + frames(span)]
        t = np.arange(len(chunk)) / SR
        # Fast, silent tail on each grain. No attack smoothing for loop beds.
        fade = np.minimum(1, (len(t) - 1 - np.arange(len(t))) / max(1, min(600, len(t) // 8)))
        chunk += wave(t) * fade

    def air(at, span, amp, lo, hi, rise, decay, rate=0, depth=.22):
        def wave(t):
            n = band(rng.normal(size=len(t)), lo, hi)
            return amp * n / rms(n) * shape(t, rise, decay) * (1 + depth * np.sin(TAU * rate * t))
        add(at, span, wave)

    def tone(at, span, amp, hz, rise, decay, bend=0, settle=.03, vib=0, fm=0):
        def wave(t):
            ph = pitch(t, hz, bend, settle)
            return amp * shape(t, rise, decay) * np.sin(
                ph + vib * np.sin(TAU * 4.1 * t) + fm * np.sin(2.003 * ph) * np.exp(-8*t))
        add(at, span, wave)

    def ring(at, hz, amp, decay, material='shell'):
        # Inharmonic, individually damped partials. Wood loses its overtones quickly.
        spectra = {
            'shell': [(1, 1), (1.46, .72), (2.17, .46), (2.85, .3), (4.4, .28), (6.38, .12)],
            'wood': [(1, 1), (2.71, .53), (4.93, .25), (7.5, .15)],
            'glass': [(1, 1), (2.005, .38), (3.06, .16), (4.17, .09), (5.42, .04)]}
        for ratio, strength in spectra[material]:
            if hz * ratio > 9700:
                continue
            tau = decay / ratio ** .66
            tone(at, 6*tau, strength * amp, hz*ratio, .0007, tau, 3*ratio, .005)

    def latch(at, amp, hz):
        air(at, .03, amp*.85, 1300, 7900, .0004, .005)
        ring(at+.001, hz, amp, .057)
        ring(at+.012, hz*.46, amp*.88, .08)
        air(at+.01, .073, amp*.63, 210, 1600, .001, .018)

    def recall(at, hz, amp, tau=.48):
        # Keep the same attack when the receiver clears. A delayed harmonic blooms behind it.
        ring(at, hz, amp, tau, 'glass')
        tone(at+.024, tau*4, amp*.60, hz/2, .028, tau*.79, -2, .08, .12, .58)
        tone(at+.052, tau*4, amp*.43, hz*1.002, .086, tau, 5, .11, .19)
        air(at, .15, amp*.11, 2000, 5200, .001, .023)

    if key == 'Room':
        # Vent, soft wood ticks, two very close fan harmonics.
        air(0, 5.45, .6, 55, 340, .02, 55, .46, .11)
        air(0, 5.45, .22, 510, 1220, .03, 50, .22)
        for hz, a in [(60.1,.39), (119.89,.33), (120.26,.22), (315.25,.09)]:
            tone(0, 5.45, a, hz, .08, 46, vib=.11)
        ring(2.78, 303, .39, .044, 'wood')
        ring(2.817, 425, .23, .04, 'wood')
    elif key == 'Yard':
        air(0, 8.45, .52, 105, 500, .03, 64, .23, .43)
        air(0, 8.45, .17, 690, 2600, .05, 52, .31, .71)
        for at in [.51, 2.94, 5.18, 6.32]:
            air(at, 1.7, .52, 610, 4900, .32, .57, 8)
        for at, hz in [(1.46, 1860), (5.33, 1510)]:
            tone(at, .215, .41, hz, .026, .104, -520, .09, .36)
            tone(at+.201, .27, .29, hz*.81, .046, .095, 410, .13, .27)
        for at in [2.34, 3.7, 6.8, 7.27]:
            for i in range(4):
                tone(at+.044*i, .028, .15, 3870, .006, .013, -110, .016)
    elif key == 'Signal':
        # The SOS breaks up in the receiver. Each burst clears before impact at +0.82.
        for at, hz, d in [(.016,392,.195),(.284,329.63,.147),(.603,440,.186)]:
            air(at-.009, d, .21, 670, 4850, .0018, .057, 26, .78)
            tone(at, d, .67, hz, .007, .14, -27, .026, .14, 1.22)
            tone(at+.009, d, .23, hz*2.003, .018, .096, 101, .009, .19)
            for step in [.042, .064, .128]:
                air(at+step, .014, .19, 1550, 7400, .0005, .0021)
        # A thin falling streak, then leave room for the impact.
        add(.34,.48,lambda t: .26*np.sin(pitch(t,152,1190,.164)) * np.sin(np.pi*t/.48)**2)
        air(.26,.56,.21,160,1300,.62,.91,11)
        for hz,a in [(65.4,.135),(130.8,.12),(196.2,.052)]:
            tone(.04, 3.25, a, hz, .31, 1.56, -.75, .63, .30)
    elif key == 'Impact':
        # A skin buckles above a low compression wave. Delayed grit falls onto soil.
        air(0,.048,.69,940,6200,.0009,.011)
        tone(.003,.93,1.03,49,.003,.184,143,.034,0,.35)
        tone(.019,1.27,.58,74,.012,.215,49,.043)
        ring(.009,154,.61,.154)
        ring(.026,268,.28,.093,'wood')
        air(.002,.62,.83,68,690,.003,.12)
        air(.06,1.95,.44,33,206,.057,.44)
        air(.085,1.34,.26,380,2200,.036,.31)
        ring(.046,347,.31,.114)
        air(.018,.48,.37,780,3830,.007,.091)
        for at in sorted(rng.uniform(.11,1.28,52)):
            gain = rng.uniform(.053,.255)*np.exp(-at*1.69)
            ring(at,rng.uniform(442,1510),gain,.029,'wood')
            air(at,.053,gain*.74,980,7850,.001,.009)
        for at, amp in [(.114,.22),(.249,.16),(.45,.073),(.712,.052)]:
            ring(at,177,amp,.084)
            air(at,.14,amp,98,520,.007,.043)
    elif key == 'Near':
        for at, a in [(.014,.84),(.238,.51)]:
            tone(at,.76,a,98,.012,.14,66,.028,0,.36)
            tone(at+.011,.47,a*.42,196,.025,.104,-8,.03)
        tone(.15,1.02,.34,392,.126,.32,-34,.09,.11,.42)
        air(.001,.84,.23,420,1450,.06,.18)
    elif key == 'Open':
        latch(.012,.52,520)
        latch(.112,.37,804)
        air(.076,.99,.41,340,4700,.021,.202,19)
        air(.167,1.21,.32,95,940,.09,.305)
        tone(.035,.72,.25,167,.025,.28,-109,.29,0,1.22)
        for i in range(11):
            at = .079+i*.013+.00125*i*i
            ring(at,621-i*18,.067,.023)
        latch(.323,.38,285)
        for at,hz,amp in [(.38,392,.58),(.65,329.63,.50),(1.04,440,.64),(1.86,587.33,.39)]:
            recall(at,hz,amp,.55)
        for hz,a in [(73.415,.29),(146.83,.32),(220,.22),(293.66,.132)]:
            tone(.24,3.4,a,hz,.28,1.17,-1,.09,.12,.10)
        air(.31,2.6,.108,1320,5900,.44,.73)
    elif key == 'Scan':
        air(.002,.31,.20,800,4620,.031,.081)
        tone(.008,.185,.31,1320,.049,.139,-1090,.112,.08,.48)
        recall(.106,783.99,.54,.23)
        recall(.238,1174.66,.38,.216)
        ring(.225,294,.21,.074,'wood')
    elif key == 'Floor':
        tone(0,.169,.74,84,.002,.032,141,.013)
        air(0,.12,.55,98,580,.001,.024)
        air(.004,.12,.22,1240,4920,.001,.023)
        ring(.008,218,.41,.036,'wood')
        air(.068,.139,.29,156,1260,.003,.028)
        ring(.075,330,.18,.021,'wood')
    elif key == 'Grass':
        tone(.001,.17,.50,77,.004,.044,92,.019)
        air(0,.19,.38,92,457,.004,.046)
        air(.005,.209,.28,800,5400,.019,.031)
        for at in rng.uniform(.007,.143,27):
            air(at,.036,rng.uniform(.02,.18),1280,7200,.001,.008)
    elif key == 'Block':
        ring(.001,257,.61,.045,'wood')
        ring(.011,760,.28,.021,'wood')
        air(.003,.067,.25,1200,5200,.0009,.009)
        ring(.017,523.25,.72,.225,'wood')
        tone(.023,1.53,.31,523.25,.014,.30,-11,.012,.22,.61)
        tone(.058,1.48,.23,1047,.032,.26,-3,.02,.092)
    elif key == 'FirstNote':
        # Installation. The glass attack grows a warm electric voice, without speech.
        latch(.006,.43,416)
        air(.041,.77,.25,220,1820,.045,.185)
        tone(.012,.53,.45,82,.018,.175,101,.03)
        recall(.38,659.25,.62,.61)
        for ratio,amp in [(.25,.32),(.5,.37),(1,.24),(1.5,.13),(2,.05)]:
            tone(.403,2.39,amp,659.25*ratio,.134,.813,-2.7,.058,.18,.29)
        air(.37,1.7,.048,2150,5600,.38,.69)
    else:
        raise KeyError(key)

    if not loop:
        # Short scattering reflections with frequency-dependent decay.
        ir = rng.normal(size=frames(.52))
        t = np.arange(len(ir))/SR
        ir = band(ir, 190, 5200)*shape(t,.018,.072)
        ir[:frames(.011)] = 0
        ir *= .17/np.linalg.norm(ir)
        for delay, level in [(.013,.12),(.026,-.086),(.043,.064),(.067,.04)]:
            ir[frames(delay)] += level
        x += signal.fftconvolve(x,ir)[:len(x)]
    x = band(x, 31, 9600)
    count = int(length * RATE + .5)
    if loop:
        # Crossfade onto the start using consecutive samples on both sides of the wrap.
        k = frames(.45)
        a = np.linspace(0,np.pi/2,k)
        x[:k] = x[:k]*np.sin(a) + x[-k:]*np.cos(a)
        x = signal.resample(x[:-k],count)
    else:
        x = signal.resample_poly(x,147,320)[:count]
        x[:12] *= np.linspace(0,1,12)
        x[-256:] *= np.linspace(1,0,256)
    x = x - np.mean(x) if loop else x
    x *= RMS[key] / rms(x)
    # Soft saturation on transients only. No gain riding between events.
    return .72 * np.tanh(x/.72)


def bank(seed=274):
    return {k:render(k,seed) for k in CUES}
