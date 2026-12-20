"""One geometric glyph set for the Field HUD, native UI and title. Requires librsvg."""
import subprocess
from pathlib import Path

root = Path(__file__).resolve().parents[2]
out = root/'Assets/Resources/Art/Marks'
out.mkdir(parents=True, exist_ok=True)
paths = {
    'Start':'M7 3.5 20 12 7 20.5Z',
    'Resume':'M3 5l7 7-7 7m9-14 7 7-7 7',
    'Chapters':'M2 5l6-2 8 3 6-2v15l-6 2-8-3-6 2zM8 3v15m8-12v15',
    'Echo':'M2 10.5v3M5.4 7v10M8.7 3v18M12 8v8m3.3-11v14m3.3-10v6M22 11v2',
    'Online':'M9 7a3 3 0 1 0 6 0 3 3 0 1 0-6 0ZM6.5 20v-3a5.5 4 0 0 1 11 0v3zM6 5.2a2.8 2.8 0 1 0 0 5.6M5 14a3.5 3.5 0 0 0-3.5 3.5v1h2M18 5.2a2.8 2.8 0 1 1 0 5.6M19 14a3.5 3.5 0 0 1 3.5 3.5v1h-2',
    'Settings':'M10 2h4l.7 2.6 2.4 1.3 2.6-.6 2 3.4-1.9 2v2.6l1.9 2-2 3.4-2.6-.6-2.4 1.3L14 22h-4l-.7-2.6-2.4-1.3-2.6.6-2-3.4 1.9-2v-2.6l-1.9-2 2-3.4 2.6.6 2.4-1.3ZM8.4 12a3.6 3.6 0 1 0 7.2 0 3.6 3.6 0 1 0-7.2 0Z',
    'Credits':'M4 4h6l1 3h2l1-3h6v5l-3 2 1 7-6 4-6-4 1-7-3-2zM7 11l5 3 5-3M9 17l3 1.7 3-1.7',
    'Exit':'M12 2v9M6.5 5a9 9 0 1 0 11 0',
    'Jump':'M4 19h16M12 15V3M5 10l7-7 7 7',
    'Sprint':'M4 12l8-6 8 6M4 19l8-6 8 6',
    'Low':'M14 5a2 2 0 1 0 4 0 2 2 0 1 0-4 0ZM4 15l5-6 4-1 3 5 5-1M13 8l-4 7 5 1 4 5M9 15l2 6H4',
    'Scope':'M4 12a8 8 0 1 0 16 0 8 8 0 1 0-16 0ZM12 1v6m0 10v6M1 12h6m10 0h6m-11 0h.1',
    'Fire':'M4 20l13-13 2-5-5 2L1 17zM6 14l2.5 2.5M10 20l10-10 3 3L13 23zM13 17l3 3',
    'Reload':'M11 3a9 9 0 1 0 8.4 4.9L16 4.5m0 5v-5h5M10 16V9l2-3 2 3v7z',
    'Kit':'M5 7l3-3h8l3 3v14H5zM9 4V2h6v2M2 11v7m20-7v7M9 10h6M8 14h8v4H8z',
    'Journal':'M6 3h14v18H6zM3 7h5m-5 5h5m-5 5h5m3-10h6m-6 4h4',
    'Pause':'M7 5h3v14H7zm7 0h3v14h-3z',
    'Interact':'M4 9V4h5m6 0h5v5m0 6v5h-5m-6 0H4v-5m4-3 4-4 4 4-4 4z',
    'Marker':'M2 12l10-10 10 10-10 10zM8 12l4-4 4 4-4 4z',
    'Save':'M4 2h12l4 4v16H4zm4 0v6h8V2m-8 19v-8h8v8',
    'Pack':'M2 7l10-5 10 5v10l-10 5-10-5zM2 7l10 5 10-5M12 12v10M7 5l10 5v4',
    'Medic':'M3 6h18v15H3zM9 6V3h6v3M9 13h6M12 10v6',
    'Radio':'M6 8h12v14H6zM7 8V1m6 7V5h3v3M9 12h6m-6 4h6m-6 3h3',
    'Audio':'M3 9h4l6-5v16l-6-5H3zM16 9a5 5 0 0 1 0 6M19 6a9 9 0 0 1 0 12',
    'Graphics':'M2 4h20v13H2zM8 21h8m-4-4v4',
    'Controls':'M7 6h10l3 2 2 10-3 1-4-4H9l-4 4-3-1 2-10zm0 3v4m-2-2h4m6 1h.15M18 10h.15',
    'Language':'M2 12a10 10 0 1 0 20 0 10 10 0 1 0-20 0ZM2 12h20M12 2c-6 5-6 15 0 20 6-5 6-15 0-20Z',
    'Access':'M1 12Q12 -3 23 12 12 27 1 12ZM8.5 12a3.5 3.5 0 1 0 7 0 3.5 3.5 0 1 0-7 0Z',
}
for name,d in paths.items():
    fill='white' if name in ('Start','Pause') else 'none'
    svg=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path stroke-linecap="round" stroke-linejoin="round" stroke="white" stroke-width="1.85" fill="{fill}" d="{d}"/></svg>'
    subprocess.run(['rsvg-convert','-w','96','-h','96','-o',str(out/(name+'.png'))],input=svg.encode(),check=True)
print('Rendered',len(paths),'marks at 96px')