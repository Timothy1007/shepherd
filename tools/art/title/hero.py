import subprocess, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
BODY="M200 156C188 130 182 104 190 82C200 62 224 66 246 82C266 94 288 102 316 102C352 95 396 95 430 101C460 98 482 78 504 60C526 46 549 56 550 82C550 108 547 132 544 156C566 206 571 262 550 312C537 350 529 396 528 452C526 512 452 541 368 543C288 543 214 516 210 456C208 398 200 352 185 312C166 262 174 204 206 152Z"
LEFT="M198 298C146 324 96 370 50 424C22 454 20 482 44 498C68 512 92 505 114 521C138 541 166 533 190 547C222 563 264 556 271 524C277 498 268 428 238 316Z"
RIGHT="M540 296C592 322 650 362 696 410C724 440 722 470 698 486C674 499 650 494 628 511C604 531 574 525 550 541C520 558 480 551 470 520C463 494 474 424 502 314Z"
EYES={'':'<g fill="#351a3f"><ellipse cx="290" cy="276" rx="15" ry="27"/><ellipse cx="362" cy="278" rx="16" ry="28"/></g><g fill="#fff"><ellipse cx="287" cy="261" rx="6" ry="8.5"/><ellipse cx="359" cy="262" rx="6.5" ry="9"/></g>',
 'Blink':'<g fill="none" stroke="#351a3f" stroke-width="6.5" stroke-linecap="round"><path d="M274 278C280 289 299 289 306 279M345 280C352 291 372 291 379 281"/></g>',
 'Fall':'<g fill="#351a3f"><ellipse cx="288" cy="274" rx="19" ry="31"/><ellipse cx="363" cy="276" rx="20" ry="32"/></g><g fill="#fff"><ellipse cx="284" cy="256" rx="8" ry="11"/><ellipse cx="359" cy="257" rx="8.5" ry="11.5"/><circle cx="295" cy="288" r="4"/><circle cx="370" cy="290" r="4"/></g>'}
SVG=f'''<defs>
<linearGradient id="b" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fb74a2"/><stop offset=".4" stop-color="#f4649a"/><stop offset=".7" stop-color="#e5548b"/><stop offset="1" stop-color="#b83f78"/></linearGradient>
<linearGradient id="l" x1=".9" y1="0" x2=".3" y2="1"><stop stop-color="#f4649a"/><stop offset=".55" stop-color="#ef5f94"/><stop offset="1" stop-color="#d04c84"/></linearGradient>
<linearGradient id="r" x1=".1" y1="0" x2=".7" y2="1"><stop stop-color="#ee6094"/><stop offset=".55" stop-color="#e4578d"/><stop offset="1" stop-color="#c0457c"/></linearGradient>
<radialGradient id="f" cx=".45" cy=".3" r=".8"><stop stop-color="#fff0d6"/><stop offset=".65" stop-color="#fbdfc3"/><stop offset="1" stop-color="#e3b7a6"/></radialGradient>
<clipPath id="c"><path d="{BODY}"/></clipPath><clipPath id="cl"><path d="{LEFT}"/></clipPath><clipPath id="cr"><path d="{RIGHT}"/></clipPath>
<filter id="g" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="13"/></filter><filter id="e" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="1.6"/></filter><filter id="s" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="5"/></filter></defs>
<g stroke="#6a2352" stroke-width="7.5" stroke-linejoin="round"><path d="{BODY}"/><path d="{LEFT}"/><path d="{RIGHT}"/></g>
<path fill="url(#b)" d="{BODY}"/>
<g clip-path="url(#c)">
<ellipse cx="366" cy="150" rx="172" ry="66" fill="#ffb0c4" opacity=".62" filter="url(#g)"/>
<path d="M176 210C168 270 184 318 206 352L240 330C204 296 192 250 196 206ZM560 206C572 266 556 318 534 356L496 332C532 298 546 250 542 204Z" fill="#b23f7b" opacity=".34" filter="url(#g)"/>
<path d="M206 336C250 414 470 414 532 334L526 392C470 440 268 440 214 394Z" fill="#8f2f66" opacity=".40" filter="url(#g)"/>
<ellipse cx="368" cy="450" rx="82" ry="40" fill="#ff86ac" opacity=".36" filter="url(#g)"/>
<path d="M250 492C320 526 420 526 486 488L490 566H240Z" fill="#8f2f66" opacity=".42" filter="url(#g)"/></g>
<path fill="url(#l)" d="{LEFT}"/><path fill="url(#r)" d="{RIGHT}"/>
<g clip-path="url(#cl)"><path d="M176 276C214 296 238 320 252 380L220 388C218 342 204 318 164 314Z" fill="#f4699a" filter="url(#s)"/>
<ellipse cx="140" cy="412" rx="58" ry="34" transform="rotate(-42 140 412)" fill="#ff93b4" opacity=".55" filter="url(#g)"/>
<path d="M248 350C276 430 284 490 262 566L206 562C240 500 246 430 234 360Z" fill="#8f2f66" opacity=".46" filter="url(#g)"/>
<path d="M118 524C108 484 124 440 158 400C140 450 138 488 150 536ZM196 550C186 506 192 460 206 416C206 466 212 506 226 556Z" fill="#8f2f66" opacity=".36" filter="url(#s)"/>
<path d="M194 294C142 322 92 368 46 422C30 440 22 456 24 472" stroke="#ffb59f" stroke-width="10" fill="none" filter="url(#e)"/></g>
<g clip-path="url(#cr)"><path d="M562 274C526 292 500 318 488 378L520 386C522 340 536 316 574 310Z" fill="#ee6294" filter="url(#s)"/>
<ellipse cx="604" cy="404" rx="58" ry="32" transform="rotate(42 604 404)" fill="#ff86ab" opacity=".45" filter="url(#g)"/>
<path d="M492 346C464 426 456 488 478 562L534 558C500 498 494 428 506 356Z" fill="#7c2a5e" opacity=".46" filter="url(#g)"/>
<path d="M624 514C634 476 618 434 584 394C602 444 604 480 592 528ZM546 544C556 502 550 456 536 412C536 462 530 502 516 550Z" fill="#7c2a5e" opacity=".36" filter="url(#s)"/></g>
<g fill="none" stroke="#7a2858" stroke-width="3.2" stroke-linecap="round"><path d="M244 340C262 392 271 440 273 490C275 520 262 545 236 552M498 338C480 390 470 440 468 490C466 520 478 543 504 549"/>
<g stroke-width="2.6" opacity=".6"><path d="M116 520C112 496 118 468 132 444M192 546C188 518 192 490 200 466M626 510C630 486 622 458 608 436M548 540C554 512 550 484 542 460"/></g></g>
<g fill="none" stroke-linecap="round">
<path d="M202 138C194 118 190 102 197 90C206 76 224 78 242 91C262 103 288 111 316 111C352 103 396 103 428 110" stroke="#ffc1a4" stroke-width="7" opacity=".9" filter="url(#e)"/><path d="M474 94C488 86 502 72 513 66C525 60 535 64 540 74" stroke="#ffc1a4" stroke-width="7" opacity=".75" filter="url(#e)"/>
<path d="M192 190C180 226 178 262 190 298" stroke="#ffb59f" stroke-width="7" opacity=".7" filter="url(#e)"/>
<g stroke="#8a3560" stroke-width="3"><path d="M206 96C214 108 219 122 220 140M202 116l20 -8M206 132l22 -5M534 80C526 94 522 108 523 126M538 100l-22 -4M536 118l-22 0"/>
<path d="M44 456C38 470 42 478 54 484C76 492 98 488 120 504C144 522 170 514 194 528C214 538 236 538 250 530" stroke-dasharray="13 9"/><path d="M702 440C708 454 704 464 692 470C668 480 646 476 622 494C598 512 570 506 546 522C526 532 506 533 492 525" stroke-dasharray="13 9"/></g></g>
<g transform="rotate(-4 338 276)"><ellipse cx="340" cy="294" rx="126" ry="98" fill="#8a315f" opacity=".5" filter="url(#g)"/><path d="M338 184C408 184 462 222 462 278C462 334 408 372 340 372C270 372 216 336 216 280C216 224 268 184 338 184Z" fill="url(#f)" stroke="#8a3560" stroke-width="3.4"/>
<path d="M230 306C264 356 412 360 448 300C436 346 392 370 338 369C284 368 242 346 230 306Z" fill="#cf9c96" opacity=".5" filter="url(#e)"/>@EYES@</g>'''
w,h=1480,1200
D=Path(sys.argv[1])      # Assets/Resources/Cozy/KingdomWeb
def shot(key):
    page=f'<!doctype html><body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 740 600">{SVG.replace("@EYES@",EYES[key])}</svg>'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as d:
        p=Path(d)/'a.html'; p.write_text(page,encoding='utf-8')
        subprocess.run([r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe","--headless=new","--disable-gpu","--hide-scrollbars","--default-background-color=00000000",f"--user-data-dir={d}/p",f"--window-size={w},{h}",f"--screenshot={d}/o.png",p.as_uri()],check=True,timeout=60,stderr=subprocess.DEVNULL,stdout=subprocess.DEVNULL)
        im=Image.open(f"{d}/o.png").convert('RGBA'); im.load()
    r=np.random.default_rng(3); px=np.asarray(im).astype(float)
    cloud=lambda n: np.asarray(Image.fromarray((r.normal(0,1,(h//n,w//n))*40+128).clip(0,255).astype('uint8')).resize((w,h),Image.BICUBIC)).astype(float)-128
    px[...,:3]*=(1+(cloud(3)*.0002+cloud(14)*.00018))[...,None]
    im=Image.fromarray(px.clip(0,255).astype('uint8'),'RGBA').crop((20,40,1460,1120)).resize((960,720),Image.LANCZOS); im.save(D/f'Hero{key}.png'); return im
from concurrent.futures import ThreadPoolExecutor
with ThreadPoolExecutor(3) as pool: a,b,f=pool.map(shot,['','Blink','Fall'])
s=Image.new('RGBA',a.size,(5,3,16,255)); s.putalpha(a.getchannel('A').filter(ImageFilter.GaussianBlur(16.))); s.resize((240,180),Image.LANCZOS).save(D/'HeroShade.png')
