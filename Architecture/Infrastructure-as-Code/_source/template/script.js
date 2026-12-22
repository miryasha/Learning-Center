(function(){
  var root=document.documentElement;
  var escH=function(s){return String(s).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;')};

  /* ---------- progress, kept in this browser (localStorage) ---------- */
  var KEY='iac.progress.v1';
  var P=(function(){try{return JSON.parse(localStorage.getItem(KEY))||{}}catch(e){return {}}})();
  P.done=P.done||{};P.check=P.check||{};P.sort=P.sort||{};
  function save(){try{localStorage.setItem(KEY,JSON.stringify(P))}catch(e){}}
  window.CourseProgress={get:function(){return P},save:save};

  /* theme */
  var tb=document.getElementById('themeBtn');
  if(tb)tb.addEventListener('click',function(){
    var c=root.getAttribute('data-theme');
    var dark=c?c==='dark':matchMedia('(prefers-color-scheme: dark)').matches;
    root.setAttribute('data-theme',dark?'light':'dark');
    try{localStorage.setItem('dcc.theme',dark?'light':'dark')}catch(e){}
  });
  try{var th=localStorage.getItem('dcc.theme');if(th)root.setAttribute('data-theme',th)}catch(e){}

  /* wide tables scroll on small screens */
  document.querySelectorAll('table').forEach(function(t){
    if(t.parentNode.classList&&t.parentNode.classList.contains('tw'))return;
    var w=document.createElement('div');w.className='tw';t.parentNode.insertBefore(w,t);w.appendChild(t);
  });

  /* printing opens every folded box */
  window.addEventListener('beforeprint',function(){document.querySelectorAll('details:not([open])').forEach(function(d){d.setAttribute('open','');d.setAttribute('data-was-closed','')})});
  window.addEventListener('afterprint',function(){document.querySelectorAll('details[data-was-closed]').forEach(function(d){d.removeAttribute('open');d.removeAttribute('data-was-closed')})});

  /* ---------- code colouring: <pre class="code" data-lang="cs|xml|sh|sql|json"> ---------- */
  var KW={
    cs:'abstract as async await base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach get goto if implicit in init int interface internal is lock long namespace new null object operator out override params partial private protected public readonly record ref required return sbyte sealed set short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using var virtual void volatile when where while yield value nameof file field global',
    sql:'select from where insert into values update set delete create table alter add column drop index primary key foreign references not null default unique begin commit rollback transaction backup database restore to disk with go if exists on and or as join left inner order by group having integer text real varchar nvarchar int bit datetime2 identity constraint vacuum pragma',
    sh:'git dotnet cd mkdir winget npm node code gh cp rm ls echo docker kubectl helm curl msiexec ssh sudo apt',
    yaml:'true false null',
    json:'true false null'
  };
  function hl(pre){
    var lang=pre.getAttribute('data-lang')||'';var src=pre.textContent;var out='';
    if(lang==='xml'||lang==='xaml'){
      out=escH(src)
        .replace(/(&lt;!--[\s\S]*?--&gt;)/g,'<span class="com">$1</span>')
        .replace(/(&lt;\/?)([\w:.]+)/g,'$1<span class="tg">$2</span>')
        .replace(/([\w:.]+)(=)(&quot;[^&]*?&quot;)/g,'<span class="attr">$1</span>$2<span class="str">$3</span>');
      pre.innerHTML=out;return;
    }
    var kws=(KW[lang]||'').split(' ');var kwset={};kws.forEach(function(k){kwset[k]=1});
    var re=lang==='sql'?/(--[^\n]*)|('(?:[^'\\]|\\.)*')|(\b\d+(?:\.\d+)?\b)|([A-Za-z_][\w]*)/g
          :(lang==='sh'||lang==='yaml')?/(#[^\n]*)|("(?:[^"\\]|\\.)*"|'[^']*')|(\b\d+(?:\.\d+)?\b)|([A-Za-z_][\w-]*)/g
          :/(\/\/[^\n]*|\/\*[\s\S]*?\*\/)|(\$?@?"(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)')|(\b\d+(?:\.\d+)?[mMfFdDL]?\b)|(\[?[A-Za-z_][\w]*)/g;
    var last=0,m;
    while((m=re.exec(src))){
      out+=escH(src.slice(last,m.index));last=re.lastIndex;
      if(m[1])out+='<span class="com">'+escH(m[1])+'</span>';
      else if(m[2])out+='<span class="str">'+escH(m[2])+'</span>';
      else if(m[3])out+='<span class="num">'+escH(m[3])+'</span>';
      else{
        var w=m[4],pre1='';
        if(w.charAt(0)==='['){
          pre1='[';w=w.slice(1);
          var before=m.index>0?src.charAt(m.index-1):'\n';
          if(!/[\s(,]/.test(before)){out+='[';pre1=''}   /* items[i] is an index, not an attribute */
        }
        var lw=lang==='sql'?w.toLowerCase():w;
        if(kwset[lw])out+=escH(pre1)+'<span class="kw">'+escH(w)+'</span>';
        else if(pre1&&lang==='cs')out+='[<span class="attr">'+escH(w)+'</span>';
        else if(lang==='cs'&&/^[A-Z]/.test(w))out+=escH(pre1)+'<span class="typ">'+escH(w)+'</span>';
        else out+=escH(pre1+w);
      }
    }
    out+=escH(src.slice(last));
    pre.innerHTML=out;
  }
  document.querySelectorAll('pre.code[data-lang]').forEach(hl);

  /* ---------- tabs: .tabs > .tab[data-t][data-tone=bad|good] ---------- */
  document.querySelectorAll('.tabs').forEach(function(box,bi){
    var tabs=[].slice.call(box.children).filter(function(c){return c.classList.contains('tab')});if(!tabs.length)return;
    var bar=document.createElement('div');bar.className='tabbar';bar.setAttribute('role','tablist');
    tabs.forEach(function(t,i){
      var b=document.createElement('button');b.type='button';b.textContent=t.getAttribute('data-t')||('Tab '+(i+1));
      b.setAttribute('role','tab');if(t.getAttribute('data-tone'))b.className=t.getAttribute('data-tone');
      b.addEventListener('click',function(){sel(i)});bar.appendChild(b);
    });
    box.insertBefore(bar,tabs[0]);box.classList.add('js');
    function sel(k){tabs.forEach(function(t,i){t.classList.toggle('on',i===k);bar.children[i].setAttribute('aria-selected',i===k?'true':'false')})}
    sel(0);
  });

  /* ---------- step-by-step diagrams ---------- */
  document.querySelectorAll('.stepper').forEach(function(st){
    var items=st.querySelectorAll('ol.steps > li'),n=items.length,i=0;if(!n)return;
    st.classList.add('js');st.tabIndex=0;
    var ol=st.querySelector('ol.steps');
    var ctl=document.createElement('div');ctl.className='ctl';
    ctl.innerHTML='<button type="button" class="btn" data-a="prev">&#9664; Back</button><span class="cnt"></span><button type="button" class="btn primary" data-a="next">Next &#9654;</button><button type="button" class="btn" data-a="all">Show all</button>';
    var narr=document.createElement('div');narr.className='narr';narr.setAttribute('aria-live','polite');
    ol.parentNode.insertBefore(ctl,ol);ol.parentNode.insertBefore(narr,ol);
    function show(k){
      i=Math.max(0,Math.min(n-1,k));
      narr.innerHTML='<span class="sn">'+(i+1)+'</span>'+items[i].innerHTML;
      ctl.querySelector('.cnt').textContent='Step '+(i+1)+' of '+n;
      ctl.querySelector('[data-a=prev]').disabled=i===0;ctl.querySelector('[data-a=next]').disabled=i===n-1;
      st.querySelectorAll('[data-on]').forEach(function(el){
        var on=el.getAttribute('data-on').split(/[\s,]+/).indexOf(String(i+1))>=0;
        el.classList.toggle('on',on);el.classList.toggle('off',!on);
      });
      narr.querySelectorAll('pre.code[data-lang]').forEach(hl);
    }
    function all(){
      st.querySelectorAll('[data-on]').forEach(function(el){el.classList.remove('off');el.classList.add('on');if(el.classList.contains('alt'))el.classList.add('off')});
      narr.innerHTML='All steps shown. Press <b>Next</b> to walk through them one at a time.';
      ctl.querySelector('.cnt').textContent='';i=-1;ctl.querySelector('[data-a=prev]').disabled=true;ctl.querySelector('[data-a=next]').disabled=false;
    }
    ctl.addEventListener('click',function(e){
      var a=e.target.closest('[data-a]');if(!a)return;a=a.getAttribute('data-a');
      if(a==='next')show(i+1);else if(a==='prev')show(i-1);else if(a==='all')all();
    });
    st.addEventListener('keydown',function(e){if(e.key==='ArrowRight'){show(i+1);e.preventDefault()}if(e.key==='ArrowLeft'){show(i-1);e.preventDefault()}});
    show(0);
  });

  /* ---------- decision helper ----------
     <div class="decide" data-a="Option A" data-b="Option B" data-default="a">
       <div class="dq" data-yes="b" data-no="a" [data-must="yes|no"]><span>Question?</span>
         <span data-why-yes>reason if yes</span><span data-why-no>reason if no</span></div>
       <div class="dres"></div>
     </div> */
  document.querySelectorAll('.decide').forEach(function(d){
    var A=d.getAttribute('data-a'),B=d.getAttribute('data-b'),def=d.getAttribute('data-default')||'a';
    var qs=[].slice.call(d.querySelectorAll('.dq'));var res=d.querySelector('.dres');if(!res){res=document.createElement('div');res.className='dres';d.appendChild(res)}
    var ans={};
    qs.forEach(function(q,i){
      var yn=document.createElement('span');yn.className='yn';yn.innerHTML='<button type="button" data-v="yes">Yes</button><button type="button" data-v="no">No</button>';
      q.appendChild(yn);
      yn.addEventListener('click',function(e){var b=e.target.closest('button');if(!b)return;ans[i]=b.getAttribute('data-v');yn.querySelectorAll('button').forEach(function(x){x.classList.toggle('sel',x===b)});draw()});
    });
    function draw(){
      var n=Object.keys(ans).length,sa=0,sb=0,must=null,why=[];
      qs.forEach(function(q,i){
        var v=ans[i];if(!v)return;
        var to=q.getAttribute('data-'+v);var w=q.querySelector('[data-why-'+v+']');
        if(to==='a')sa++;else if(to==='b')sb++;
        if(q.getAttribute('data-must')===v&&to)must=to;
        if(w&&w.innerHTML.trim())why.push(w.innerHTML);
      });
      if(!n){res.className='dres';res.innerHTML='Answer the questions above. The pick appears here.';return}
      var pick=must||(sa===sb?def:(sa>sb?'a':'b'));
      res.className='dres'+(n===qs.length||must?' done':'');
      res.innerHTML=(n<qs.length&&!must?'<div style="font-size:.78rem;color:var(--ink-3)">So far ('+n+' of '+qs.length+' answered):</div>':'')+
        '<div class="pick">Pick: '+escH(pick==='a'?A:B)+'</div>'+(must?'<div style="font-size:.8rem">One answer settles it on its own.</div>':'')+
        (why.length?'<ul>'+why.map(function(x){return '<li>'+x+'</li>'}).join('')+'</ul>':'');
    }
    draw();
  });

  /* ---------- file tree explorer ----------
     <div class="tree"><ul class="ft"><li class="dir"><span class="nm">src/</span><div class="nt">note</div><ul>…</ul></li></ul></div> */
  document.querySelectorAll('.tree').forEach(function(tr){
    var note=tr.querySelector('.ftnote');if(!note){note=document.createElement('div');note.className='ftnote';tr.appendChild(note)}
    var intro=note.innerHTML.trim()||'Click a folder or a file to see what goes in it, and why.';note.innerHTML=intro;
    tr.querySelectorAll('li').forEach(function(li){if(li.querySelector(':scope>ul'))li.classList.add('dir')});
    function pathOf(li){var p=[];while(li&&li.tagName==='LI'){var nm=li.querySelector(':scope>.nm');if(nm)p.unshift(nm.childNodes[0].textContent.trim());li=li.parentElement.closest('li')}return p.join('/').replace(/\/\//g,'/')}
    tr.addEventListener('click',function(e){
      var nm=e.target.closest('.nm');if(!nm||!tr.contains(nm))return;var li=nm.parentElement;
      tr.querySelectorAll('.nm.sel').forEach(function(x){x.classList.remove('sel')});nm.classList.add('sel');
      var nt=li.querySelector(':scope>.nt');
      if(li.classList.contains('dir')&&(!nt||nm.classList.contains('was')))li.classList.toggle('shut');
      nm.classList.add('was');
      note.innerHTML='<span class="p">'+escH(pathOf(li))+'</span>'+(nt?nt.innerHTML:'<p style="color:var(--ink-3)">No note for this one: it holds what its name says.</p>');
      note.querySelectorAll('pre.code[data-lang]').forEach(hl);
    });
    tr.querySelectorAll('.nm').forEach(function(nm){nm.tabIndex=0;nm.addEventListener('keydown',function(e){if(e.key==='Enter'||e.key===' '){e.preventDefault();nm.click()}})});
  });

  /* ---------- sorting game ----------
     <div class="sorter" id="…"><div class="sh">Where does it go?</div>
       <div class="bins"><button data-bin="v">View</button>…</div>
       <ol class="items"><li data-bin="vm">What to place<div class="why">Why</div></li>…</ol></div> */
  document.querySelectorAll('.sorter').forEach(function(so){
    var id=so.id||'sorter';var items=[].slice.call(so.querySelectorAll('ol.items>li'));var bins=[].slice.call(so.querySelectorAll('.bins button'));if(!items.length)return;
    var cur=document.createElement('div');cur.className='card-now';
    var ver=document.createElement('div');ver.className='verdict';
    var nav=document.createElement('div');nav.className='ctl';nav.style.cssText='display:flex;gap:.4rem;align-items:center;flex-wrap:wrap';
    nav.innerHTML='<button type="button" class="btn primary" data-n>Next &#9654;</button><span class="cnt" style="font-family:var(--f-mono);font-size:.75rem;color:var(--ink-3)"></span>';
    var binsEl=so.querySelector('.bins');so.insertBefore(cur,binsEl);so.appendChild(ver);so.appendChild(nav);
    var k=0,right=0,locked=false;
    function show(){
      locked=false;ver.className='verdict';ver.innerHTML='';bins.forEach(function(b){b.classList.remove('right','wrong');b.disabled=false});
      if(k>=items.length){
        cur.innerHTML='<b>Done: '+right+' of '+items.length+' in the right place.</b> '+(right===items.length?'You have the idea.':'Go over the ones you missed, then play again.');
        bins.forEach(function(b){b.disabled=true});
        var best=P.sort[id];if(!best||right>best.right){P.sort[id]={right:right,total:items.length};save()}
        nav.querySelector('[data-n]').textContent='Play again';nav.querySelector('.cnt').textContent='';return;
      }
      var it=items[k].cloneNode(true);var w=it.querySelector('.why');if(w)w.remove();
      cur.innerHTML=it.innerHTML;cur.querySelectorAll('pre.code[data-lang]').forEach(hl);
      nav.querySelector('[data-n]').innerHTML='Skip &#9654;';
      nav.querySelector('.cnt').textContent=(k+1)+' of '+items.length+' · '+right+' right';
    }
    binsEl.addEventListener('click',function(e){
      var b=e.target.closest('button');if(!b||locked||k>=items.length)return;locked=true;
      var want=items[k].getAttribute('data-bin');var ok=b.getAttribute('data-bin')===want;if(ok)right++;
      b.classList.add(ok?'right':'wrong');bins.forEach(function(x){if(x.getAttribute('data-bin')===want)x.classList.add('right');x.disabled=true});
      var w=items[k].querySelector('.why');ver.className='verdict '+(ok?'ok':'no');ver.innerHTML=(ok?'<b>Right.</b> ':'<b>Not quite.</b> ')+(w?w.innerHTML:'');
      nav.querySelector('[data-n]').innerHTML='Next &#9654;';
      nav.querySelector('.cnt').textContent=(k+1)+' of '+items.length+' · '+right+' right';
    });
    nav.addEventListener('click',function(e){if(!e.target.closest('[data-n]'))return;if(k>=items.length){k=0;right=0}else k++;show()});
    show();
  });

  /* ---------- checklists that remember: ul.checklist#id > li ---------- */
  document.querySelectorAll('ul.checklist').forEach(function(ul,ui){
    var id=ul.id||('cl-'+ui);var st=P.check[id]||[];var lis=[].slice.call(ul.children);
    var cnt=document.createElement('div');cnt.className='cl-count';ul.parentNode.insertBefore(cnt,ul.nextSibling);
    lis.forEach(function(li,i){
      var cb=document.createElement('input');cb.type='checkbox';cb.id=id+'-'+i;cb.checked=st.indexOf(i)>=0;
      var lab=document.createElement('label');lab.htmlFor=cb.id;while(li.firstChild)lab.appendChild(li.firstChild);
      li.appendChild(cb);li.appendChild(lab);li.classList.toggle('ok',cb.checked);
      cb.addEventListener('change',function(){li.classList.toggle('ok',cb.checked);var s=[];lis.forEach(function(l,j){if(l.querySelector('input').checked)s.push(j)});P.check[id]=s;save();count()});
    });
    function count(){var c=(P.check[id]||[]).length;cnt.textContent=c+' of '+lis.length+' ticked'+(c===lis.length?' · all done':'')}
    count();
  });

  /* ---------- left navigation: parts, modules, sections; search ---------- */
  var NAV=null;
  (function(){
    var holder=document.getElementById('navdata'),side=document.getElementById('sidenav');if(!holder||!side)return;
    var N;try{N=JSON.parse(holder.textContent)}catch(e){return}NAV=N;
    var open={};open[N.current]=true;
    function modHtml(m){
      var cur=m.id===N.current,isOpen=!!open[m.id],dn=!!P.done[m.id];
      var h='<li class="mod'+(cur?' cur':'')+(dn?' done':'')+'" data-id="'+m.id+'"><a href="'+m.href+'"><span class="n">'+m.n+'</span><span>'+escH(m.title)+'</span>'+((m.secs.length)?'<span class="car" data-car="'+m.id+'">'+(isOpen?'&#9662;':'&#9656;')+'</span>':'')+'</a>';
      if(isOpen&&m.secs.length){
        h+='<ul class="sub">';
        m.secs.forEach(function(s){
          h+='<li><a href="'+(cur?'':m.href)+'#'+s.id+'" data-sec="'+s.id+'">'+escH(s.t)+'</a>';
          var ts=m.tasks.filter(function(t){return t.sec===s.id});
          if(ts.length){h+='<ul class="sub">';ts.forEach(function(t){h+='<li><a class="tlink" href="'+(cur?'':m.href)+'#'+t.id+'" data-sec="'+t.id+'">'+escH(t.t)+'</a></li>'});h+='</ul>'}
          h+='</li>';
        });
        h+='</ul>';
      }
      return h+'</li>';
    }
    function tree(){
      var h='';
      N.parts.forEach(function(p){
        var d=p.mods.filter(function(m){return P.done[m.id]}).length;
        h+='<div class="grp">'+(p.n?'Part '+p.n+' &middot; ':'')+escH(p.title)+' <span style="float:right;font-family:var(--f-mono);letter-spacing:0">'+d+'/'+p.mods.length+'</span></div><ul>';p.mods.forEach(function(m){h+=modHtml(m)});h+='</ul>'});
      return h;
    }
    function results(q){
      var toks=q.toLowerCase().split(/\s+/).filter(Boolean),out=[];
      var hit=function(hay){hay=hay.toLowerCase();for(var i=0;i<toks.length;i++)if(hay.indexOf(toks[i])<0)return false;return true};
      var mark=function(t){var r=escH(t);toks.forEach(function(k){r=r.replace(new RegExp('('+k.replace(/[.*+?^${}()|[\]\\]/g,'\\$&')+')','ig'),'<mark>$1</mark>')});return r};
      N.parts.forEach(function(p){p.mods.forEach(function(m){
        var cur=m.id===N.current,base=cur?'':m.href;
        var where=(m.n?'Module '+m.n+' · ':'')+m.title;
        m.tasks.forEach(function(t){if(hit(t.t+' '+t.kw+' '+m.title))out.push({w:0,h:base+'#'+t.id,t:t.t,s:where})});
        m.secs.forEach(function(s){if(hit(s.t+' '+s.kw+' '+m.title))out.push({w:1,h:base+'#'+s.id,t:s.t,s:where})});
        if(hit(m.title+' '+m.kw))out.push({w:2,h:m.href,t:m.title,s:where})});});
      out.sort(function(a,b){return a.w-b.w});
      if(!out.length)return '<div class="none">Nothing found. Try another word.</div>';
      return '<ul class="res">'+out.slice(0,40).map(function(r){return '<li><a href="'+r.h+'"><span>'+mark(r.t)+'</span><small>'+escH(r.s)+'</small></a></li>'}).join('')+'</ul>';
    }
    side.innerHTML='<a class="home" href="'+N.hub+'"><small>'+escH(N.org)+'</small>'+escH(N.title)+'</a><div class="srch"><input type="search" id="navq" placeholder="Search this page" aria-label="Search this page" autocomplete="off"><span class="kbd-hint">/</span></div><div id="navbody"></div>';
    var body=document.getElementById('navbody'),q=document.getElementById('navq');
    function draw(){body.innerHTML=q.value.trim()?results(q.value.trim()):tree();spy()}
    window.__redrawNav=draw;
    q.addEventListener('input',draw);
    q.addEventListener('keydown',function(e){if(e.key==='Escape'){q.value='';draw();q.blur()}if(e.key==='Enter'){var a=body.querySelector('a');if(a)a.click()}});
    document.addEventListener('keydown',function(e){var t=document.activeElement.tagName;if(e.key==='/'&&t!=='INPUT'&&t!=='TEXTAREA'&&t!=='SELECT'){e.preventDefault();openNav();q.focus()}});
    body.addEventListener('click',function(e){var c=e.target.closest('[data-car]');if(c){e.preventDefault();var id=c.getAttribute('data-car');open[id]=!open[id];draw()}else if(e.target.closest('a'))closeNav()});
    var btn=document.getElementById('navBtn'),scrim=document.getElementById('scrim');
    function openNav(){side.classList.add('open');if(scrim)scrim.classList.add('open')}
    function closeNav(){side.classList.remove('open');if(scrim)scrim.classList.remove('open')}
    if(btn)btn.addEventListener('click',function(){side.classList.contains('open')?closeNav():openNav()});
    if(scrim)scrim.addEventListener('click',closeNav);
    var targets=[].slice.call(document.querySelectorAll('section[id], .task[id]'));
    function spy(){
      var y=window.scrollY+120,curId=null;
      targets.forEach(function(t){if(t.offsetParent!==null&&t.getBoundingClientRect().top+window.scrollY<=y)curId=t.id});
      body.querySelectorAll('a[data-sec]').forEach(function(a){a.classList.toggle('on',a.getAttribute('data-sec')===curId)});
    }
    window.addEventListener('scroll',spy,{passive:true});
    draw();
    var curLi=body.querySelector('li.cur');if(curLi)side.scrollTop=Math.max(0,curLi.offsetTop-120);
  })();

  /* ---------- "mark this module done" ---------- */
  document.querySelectorAll('.donebox[data-id]').forEach(function(b){
    var id=b.getAttribute('data-id');var btn=b.querySelector('button');var txt=b.querySelector('.dt');
    function draw(){var d=!!P.done[id];b.classList.toggle('is-done',d);btn.textContent=d?'Mark as not done':'Mark this module done';btn.className='btn'+(d?'':' primary');
      txt.innerHTML=d?'<b>Done.</b> Your progress is saved in this browser. Go on to the next module below.':'Finished the picture, the practice and the check? Mark it, and the start page moves you on.'}
    btn.addEventListener('click',function(){if(P.done[id])delete P.done[id];else P.done[id]=new Date().toISOString().slice(0,10);save();draw();if(window.__redrawNav)window.__redrawNav()});
    draw();
  });

  /* ---------- the hub: progress bars, done cards, "next up" ---------- */
  (function(){
    var cards=[].slice.call(document.querySelectorAll('a.card[data-id]'));if(!cards.length)return;
    var next=null;
    cards.forEach(function(c){var d=!!P.done[c.getAttribute('data-id')];c.classList.toggle('done',d);if(!d&&!next)next=c});
    if(next)next.classList.add('next');
    document.querySelectorAll('[data-partbar]').forEach(function(pb){
      var ids=pb.getAttribute('data-partbar').split(' ');var d=ids.filter(function(i){return P.done[i]}).length;
      pb.querySelector('.prog>i').style.width=(100*d/ids.length)+'%';pb.querySelector('.pt').textContent=d+' of '+ids.length+' done';
    });
    var all=cards.length,dn=cards.filter(function(c){return c.classList.contains('done')}).length;
    var tot=document.getElementById('totalbar');
    if(tot){tot.querySelector('.prog>i').style.width=(100*dn/all)+'%';tot.querySelector('.pt').textContent=dn+' of '+all+' modules done'}
    var nu=document.getElementById('nextup');
    if(nu){
      if(next){nu.innerHTML='<span class="k">'+(dn?'Next up':'Start here')+'</span><a href="'+next.getAttribute('href')+'" style="font-weight:600">'+escH(next.querySelector('.ct').textContent)+'</a><span style="color:var(--ink-3);font-size:.85rem">'+escH(next.querySelector('.no').textContent)+'</span>'}
      else nu.innerHTML='<span class="k">Finished</span><span>Every module is done. Keep the build brief and its checklists close: they are the plan for your first real system.</span>';
    }
    var rs=document.getElementById('resetProgress');
    if(rs)rs.addEventListener('click',function(){if(confirm('Clear every tick and "done" mark saved in this browser?')){try{localStorage.removeItem(KEY)}catch(e){}location.reload()}});
  })();

  /* ---------- opening a link to something folded away opens it ---------- */
  function reveal(id){
    if(!id)return;var el=document.getElementById(decodeURIComponent(id));if(!el)return;
    if(el.matches&&el.matches('section.deep')){var d=el.querySelector(':scope>details');if(d)d.open=true}
    if(el.tagName==='DETAILS')el.open=true;
    var p=el.parentElement;while(p){if(p.tagName==='DETAILS')p.open=true;p=p.parentElement}
    setTimeout(function(){el.scrollIntoView({block:'start'})},0);
  }
  window.addEventListener('hashchange',function(){reveal(location.hash.slice(1))});
  document.addEventListener('click',function(e){var a=e.target.closest&&e.target.closest('a[href^="#"]');if(a){var id=a.getAttribute('href').slice(1);if(id&&id===location.hash.slice(1))reveal(id)}});
  if(location.hash)reveal(location.hash.slice(1));
})();
