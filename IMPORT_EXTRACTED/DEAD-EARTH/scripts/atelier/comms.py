"""Render English dialogue to local Vorbis, pairing every clip with timed English/Farsi text.
Run with kokoro-onnx 0.6.1, v1.0 English model / voices and ffmpeg on PATH.
"""
import json
from pathlib import Path
import re
import subprocess
import sys

root=Path(__file__).resolve().parents[2]/'Assets'
out=root/'Resources/Audio/Voice'
out.mkdir(parents=True,exist_ok=True)
profiles={
    'Ajax':('am_onyx','am_eric',1.08,.944,'آژاکس'),
    'Cypher':('bm_george','bm_daniel',1.09,.968,'سایفر'),
    'Shadow':('am_fenrir','am_echo',1.12,.91,'سایه'),
    'Medix':('am_michael','am_liam',1.05,1,'مدیکس'),
    'Blaze':('am_puck','am_onyx',1.07,.911,'بلیز'),
    'Dr. Eldraski':('bm_lewis','bm_fable',1.04,1.03,'دکتر الدراسکی'),
    'General Crow':('am_santa','am_adam',1.01,.89,'ژنرال کرو'),
    'Dr. Marlowe':('bm_daniel','bm_george',1.04,.904,'دکتر مارلو'),
    'Unknown recording':('af_kore','af_sarah',.99,.963,'صدای ناشناس'),
    'Pilot':('am_echo','am_fenrir',1.11,1.06,'خلبان'),
}
subtitles=[
  'آژاکس، صدا رو داری؟ فرصت فرود داره از دست می‌ره. تا به پناهگاه نرسیدی فرستنده رو خاموش نگه دار.',
  'فرستنده از کار افتاده. دورم فقط تکه‌های لاشه و آب شوره. از بقیه تیم خبری نیست.',
  'رد لاشه رو بگیر. کیت درمان رو پیدا کن و از کلبه رله گزارش بده.',
  'دو گشت توی ساحل هستن. یکی شن‌ها رو زیر نظر داره، اون یکی حواسش به حاشیه جنگله.',
  'دنبال بازمانده نیستن. دارن از چیزی محافظت می‌کنن.',
  'آزمایش مهار هفت. شبکه ساحلی محدوده سلاح نیست. این یک مرز انتشار است.',
  'این صدا توی پرونده مأموریت من نیست. نگهش دار. روی کانال عمومی چیزی نفرست.',
  'شما را برای هسته داده فرستادند. این یک پوشش بود. سامانه‌ای را آزمایش می‌کنند که یک منطقه را غیرقابل سکونت می‌کند.',
  'کیا؟',
  'ژنرال کرو جزیره را کنترل می‌کند. مارلو سیستم را طراحی کرد. کرو اهرم فشار می‌خواهد. مارلو می‌خواهد ثابت کند می‌شود دنیا را با ترس مهندسی کرد.',
  'حلقه پاکسازی در حال حرکته. مسیر رودخونه، همین حالا. فقط یه بار می‌تونم پوشش دود بدم.',
  'زخم رو می‌تونم ببندم، جای خالی یه تیم رو نه. بگو کی به قرار نرسید.',
  'توی ماشین یه اسیر زنده هست. یا جعبه رو برمی‌داریم یا قفس رو باز می‌کنیم. قبل از برگشت گشت تصمیم بگیر.',
  'این کلید با گواهی قدیمی سایه امضا شده. بهم گفت هفته‌ها پیش گمش کرده.',
  'پژواک‌ها ضبط گذشته نیستند. اثر سیگنال شبکه کنترل‌اند. مفیدند، ولی می‌توان تغییرشان داد.',
  'پس هر بخش رو با گزارش واقعی می‌سنجیم. دیگه به یه صدا فقط چون اسممون رو می‌دونه اعتماد نمی‌کنم.',
  'آرشیو رو نابود کن. این دستور مستقیمه.',
  'کلید فرماندهی شما پیش از ورود لغو شده. یا تحت فشاری یا کسی داره به جای شما حرف می‌زنه.',
  'یه مسیر بهشون دادم. گروگان‌ها دستشون بود. فکر کردم می‌تونم با یه راه، جونشون رو بخرم.',
  'اینکه کی بهای اون معامله رو می‌ده دست تو نبود. حالا من تصمیم می‌گیرم چی بشه.',
  'فکر می‌کنی این جزیره یک حادثه است. این یک نمایش است. دنیا فقط وقتی هزینه را ببیند گوش می‌دهد.',
  'کرو سلاح می‌خواست. من یک وضعیت ساختم. سلاح نبرد را پایان می‌دهد، وضعیت تعیین می‌کند چه کسی اجازه دارد آنجا زندگی کند.',
  'کانال وصله. اگه آرشیو رو بفرستی، دیگه نمی‌شه برش گردوند.',
  'خوبه. حقیقت نباید به اجازه نیاز داشته باشه.',
]
rows=re.findall(r'new CampaignDialogueBeat\("(.*?)","(.*?)","(.*?)","(.*?)"\)',(root/'Scripts/Story/CampaignContent.cs').read_text())
assert len(rows)==len(subtitles)
rows=[(*r,s) for r,s in zip(rows,subtitles)]+[
  ('check','01-01','Ajax','Copy. No beacon. I see three towers. The briefing showed two.','دریافت شد. فرستنده خاموشه. سه تا برج می‌بینم. توی گزارش دوتا بود.'),
  ('grid','01-01','Cypher','Defensive perimeter only. Recover the core and get out.','فقط یک محیط دفاعیه. هسته رو بردار و خارج شو.'),
  ('loop','01-01','Cypher','Keep your beacon dark. Keep your beacon dark.','فرستنده رو خاموش نگه دار. فرستنده رو خاموش نگه دار.'),
  ('mayday','01-01','Pilot','Controls are gone! Brace for impact!','کنترل از دست رفت! برای برخورد آماده باشید!'),
  ('kit','01-01','Medix','One trauma kit. Save it for the worst injury. The weapons case washed up ahead.','یه کیت درمانه. نگهش دار برای زخم جدی. صندوق سلاح کمی جلوتره.'),
  ('tape','01-01','Unknown recording','Beacon acquired. Mark the crash site. Send both patrols to the relay.','فرستنده پیدا شد. محل سقوط را علامت بزنید. هر دو گشت را به رله بفرستید.'),
  ('wounded','01-01','Pilot','I saw the beacon light up. You never touched it.','دیدم چراغ فرستنده روشن شد. تو اصلاً بهش دست نزدی.'),
  ('rescue','01-02','Medix','He has a pulse. You did right, Ajax. I will take him from here.','نبض داره. کار درستی کردی آژاکس. از اینجا به بعدش با من.'),
  ('leave','01-02','Medix','You kept the kit. I will try to reach him before the patrol does.','کیت رو نگه داشتی. سعی می‌کنم قبل از گشت بهش برسم.'),
  ('forest','01-02','Shadow','East ridge. Get above the outpost. Their patrol radio is still live.','یال شرقی. برو بالای پایگاه. رادیوی گشت هنوز وصله.'),
  ('patrol','01-02','Blaze','Jammer on the west side. Cut the power. That will release the cell lock.','مختل‌کننده سمت غربه. برقش رو قطع کن تا قفل سلول باز بشه.'),
  ('breach','01-02','Cypher','Cell open. Bring Eldraski out alive. Leave the raw files behind.','سلول باز شد. الدراسکی رو زنده بیار. فایل‌های خام رو جا بذار.'),
  ('early','01-03','Dr. Eldraski','The purge is early. Someone knew you were coming.','پاکسازی زود شروع شد. کسی می‌دانست شما می‌آیید.'),
  ('locator','01-03','Shadow','A scout left a tracker near the cave exit. Kill its signal.','یه دیده‌بان نزدیک خروجی غار ردیاب گذاشته. سیگنالش رو قطع کن.'),
  ('exit','01-03','Ajax','Tracker is dark. The river is just ahead.','ردیاب خاموشه. رودخونه همین جلوئه.'),
  ('evac','01-03','Cypher','I have your flare. North ridge, five minutes. Do not use the command channel.','منور رو می‌بینم. پنج دقیقه دیگه یال شمالی. از کانال فرماندهی استفاده نکن.'),
  ('proof','01-03','Ajax','Then listen carefully. Someone sent those patrols before we went down.','پس خوب گوش کن. قبل از سقوط ما کسی اون گشت‌ها رو فرستاده بود.'),
]
if len(sys.argv)>2:
    import onnxruntime as ort
    from kokoro_onnx import Kokoro
    op=ort.SessionOptions();op.intra_op_num_threads=2;op.inter_op_num_threads=1
    model=Kokoro.from_session(ort.InferenceSession(sys.argv[1],op),sys.argv[2])
timed=[]
for key,mission,speaker,text,fa in rows:
    v1,v2,speed,rate,name=profiles[speaker]
    dest=out/(key+'.ogg')
    if not dest.exists() and len(sys.argv)>2:
        style=.76*model.get_voice_style(v1)+.24*model.get_voice_style(v2)
        words=text.replace('Eldraski','Eldrahski').replace('Ajax','Ay-jacks')
        wave,hz=model.create(words,voice=style,speed=speed,lang='en-gb' if v1[0]=='b' else 'en-us')
        clip='highpass=f=100,lowpass=f=8100'
        if speaker not in ('Ajax','Dr. Eldraski','Pilot','General Crow','Dr. Marlowe'):
            clip='highpass=f=285,lowpass=f=3900,equalizer=f=1880:t=q:w=1.4:g=3,acrusher=bits=10:mix=0.2'
        if key in ('tape','dlg.trace.01','loop'):clip+=',aecho=0.8:0.82:127:0.28'
        chain=f'asetrate={int(hz*rate)},aresample=24000,{clip},loudnorm=I=-15:TP=-1.5:LRA=8'
        subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(hz),'-ac','1','-i','pipe:0','-af',chain,'-ar','24000','-c:a','libvorbis','-q:a','3',str(dest)],input=wave.astype('<f4').tobytes(),check=True)
    duration=0
    if dest.is_file():
        duration=float(subprocess.check_output(['ffprobe','-v','quiet','-show_entries','format=duration','-of','csv=p=0',str(dest)]))
    timed.append(dict(id=key,mission=mission,speaker=speaker,name=name,en=text,fa=fa,seconds=round(duration,3)))
    print(key,duration,flush=True)
(root/'Resources/Comms.json').write_text(json.dumps(dict(lines=timed),indent=1,ensure_ascii=False)+'\n')