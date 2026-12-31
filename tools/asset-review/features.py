"""Local fitted controls on the unmodified MakeHuman HM08 mesh, zero-based.
l = model's own left (+X), r = model's right (-X). Use BEFORE UV splitting.
Brow points indicate the supraorbital surface, not separate eyebrow hairs.
The two teeth indices are the incisor edges on the respective proxy groups.
They are helper vertices only and not part of the exported body quads.
"""
FEATURES = {
    'nose_bridge':132, 'nose_tip':5054, 'nose_base':317, 'philtrum':5072,
    'upper_lip':466, 'lower_lip':495, 'inner_upper_lip':474, 'inner_lower_lip':523,
    'chin':5162, 'chin_tip':733, 'chin_base':747,
    'upper_teeth':15069, 'lower_teeth':15010,
    'l_brow_inner':6983,'l_brow_mid':6979,'l_brow_outer':6982,
    'r_brow_inner':208,'r_brow_mid':204,'r_brow_outer':207,
    'l_lid_top':6785,'l_lid_bottom':6828,'l_eye_inner':6850,'l_eye_outer':6805,'l_eye_fold':6874,
    'r_lid_top':1,'r_lid_bottom':44,'r_eye_inner':66,'r_eye_outer':21,'r_eye_fold':90,
    'l_nostril':7153,'l_nose_wing':11673,'r_nostril':393,'r_nose_wing':5056,
    'l_mouth_corner':7185,'l_mouth_seam':7192,'r_mouth_corner':425,'r_mouth_seam':432,
    'l_ear':12044,'l_ear_top':12012,'l_ear_lobe':12340,'l_ear_front':12055,
    'r_ear':5445,'r_ear_top':5413,'r_ear_lobe':5743,'r_ear_front':5456,
    'l_cheek':6968,'r_cheek':192,'l_jaw':11896,'r_jaw':5290
}

# Connected surface edge sequences. Eye/brow rows run medial to lateral,
# mouth rows from centre to the respective commissure. Nostril rings close.
ARCS = {
    'l_brow':[6983,6980,6979,6981,6982,6987],
    'r_brow':[208,205,204,206,207,212],
    'l_upper_lid':[6850,6847,6886,6844,6841,6838,6785,6784,6790,6793,6796,6799,6802,6805],
    'r_upper_lid':[66,63,102,60,57,54,1,0,6,9,12,15,18,21],
    'l_lower_lid':[6850,6853,6856,6837,11695,6834,6831,6828,6825,6820,6817,6814,11693,6811,6808,6805],
    'r_lower_lid':[66,69,72,53,5080,50,47,44,41,36,33,30,5078,27,24,21],
    'l_upper_mouth':[474,7229,7228,7227,7226,11964,7225,7179,7178,7193,10400,7191,7192],
    'r_upper_mouth':[474,473,472,471,470,5362,469,419,418,433,3732,431,432],
    'l_lower_mouth':[493,7242,7236,7230,7197,7204,10375,7192],
    'r_lower_mouth':[493,487,481,475,437,444,3707,432],
    'l_nostril_ring':[7141,7144,7143,7142,7152,7145,7146,7147,7148,7149,7150,7151,7141],
    'r_nostril_ring':[381,384,383,382,392,385,386,387,388,389,390,391,381]
}
