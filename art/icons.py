# Vector NotifyVice icon on a 1024 unit canvas, in the same style and colours as the LogVice and PolicyVice icons:
# the three lines on the left, and a bell sending out waves where LogVice has its magnifier.
NAVY, CYAN, PINK = '#011133', '#00EEFE', '#FF199A'

BELL = 'M 560 590 C 560 470 572 372 670 362 C 768 372 780 470 780 590 L 812 626 L 528 626 Z'
CLAPPER = 'M 632 646 A 38 38 0 0 0 708 646'
WAVES = ['M 765 305.5 A 190 190 0 0 1 848.5 405', 'M 800 244.8 A 260 260 0 0 1 914.3 381.1']


def at_least(size, base, table):
    px = table.get(size, 0)
    return max(base, px * 1024.0 / size)


def app(size):
    w = at_least(size, 40, {16: 1.3, 20: 1.4, 24: 1.5, 32: 1.6, 40: 1.8, 48: 1.9, 64: 2.3})
    lines = [(155, 420, 358), (155, 390, 483), (155, 340, 608)] if size > 16 else [(155, 400, 400), (155, 340, 590)]
    parts = ['<rect x="20" y="20" width="984" height="984" rx="150" fill="%s"/>' % NAVY]
    for x0, x1, y in lines:
        parts.append('<line x1="%g" y1="%g" x2="%g" y2="%g" stroke="%s" stroke-width="%g" stroke-linecap="round"/>' % (x0 + w / 2, y, x1, y, CYAN, w))
    parts.append('<line x1="670" y1="318" x2="670" y2="362" stroke="%s" stroke-width="%g" stroke-linecap="round"/>' % (PINK, w))
    parts.append('<path d="%s" fill="none" stroke="%s" stroke-width="%g" stroke-linecap="round" stroke-linejoin="round"/>' % (BELL, PINK, w))
    parts.append('<path d="%s" fill="none" stroke="%s" stroke-width="%g" stroke-linecap="round"/>' % (CLAPPER, PINK, w))
    waves = WAVES if size > 20 else WAVES[:1]
    for d in waves:
        parts.append('<path d="%s" fill="none" stroke="%s" stroke-width="%g" stroke-linecap="round"/>' % (d, CYAN, w))
    return '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">' + ''.join(parts) + '</svg>'
