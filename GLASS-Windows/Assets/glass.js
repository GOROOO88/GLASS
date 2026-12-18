(() => {
  "use strict";
  const app = document.querySelector("#app");
  const page = document.body.dataset.page;
  const bridge = window.chrome?.webview;
  const send = (type, data = {}) => bridge?.postMessage({type, ...data});
  const esc = value => String(value ?? "").replace(/[&<>"']/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
  const icons = {
    search:'<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
    spark:'<path d="m12 2 2.2 6.8L21 11l-6.8 2.2L12 20l-2.2-6.8L3 11l6.8-2.2Z"/><path d="m20 2 .8 2.2L23 5l-2.2.8L20 8l-.8-2.2L17 5l2.2-.8Z"/>',
    mic:'<rect x="9" y="2" width="6" height="13" rx="3"/><path d="M5 11a7 7 0 0 0 14 0M12 18v4"/>',
    sound:'<path d="M3 9v6m4-10v14m5-17v20m5-15v10m4-8v6"/>',
    more:'<circle cx="5" cy="12" r="1"/><circle cx="12" cy="12" r="1"/><circle cx="19" cy="12" r="1"/>',
    down:'<path d="m6 9 6 6 6-6"/>', right:'<path d="M4 12h15m-6-6 6 6-6 6"/>',
    left:'<path d="m15 5-7 7 7 7"/>', forward:'<path d="m9 5 7 7-7 7"/>',
    folder:'<path d="M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z"/>',
    game:'<path d="M8 7h8c3 0 4 2 5 6l1 4c.5 2-2 3-3.5 1L16 15H8l-2.5 3c-1.5 2-4 1-3.5-1l1-4c1-4 2-6 5-6Z"/><path d="M8 9v5m-2.5-2.5h5m5 0h.1m3-2h.1"/>',
    work:'<rect x="3" y="7" width="18" height="14" rx="2"/><path d="M8 7V5a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2M3 13h18m-10 0v3h2v-3"/>',
    bag:'<path d="M5 8h14l2 13H3Z"/><path d="M9 9V6a3 3 0 0 1 6 0v3"/>',
    bookmark:'<path d="M6 3h12v18l-6-4-6 4Z"/>',
    clock:'<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    plus:'<path d="M12 4v16M4 12h16"/>', palette:'<path d="M12 3a9 9 0 1 0 0 18h1a2 2 0 0 0 1-3.7 2 2 0 0 1 1-3.7h2a4 4 0 0 0 4-4C21 5.5 17 3 12 3Z"/><circle cx="7.5" cy="11" r="1"/><circle cx="10" cy="7" r="1"/><circle cx="15" cy="7" r="1"/>',
    layers:'<path d="m12 3 9 5-9 5-9-5Zm-9 9 9 5 9-5m-18 4 9 5 9-5"/>',
    blur:'<circle cx="12" cy="12" r="4"/><path d="M12 2v3m0 14v3M2 12h3m14 0h3M5 5l2 2m10 10 2 2M19 5l-2 2M7 17l-2 2"/>',
    image:'<rect x="3" y="4" width="18" height="16" rx="3"/><circle cx="8" cy="9" r="1.5"/><path d="m4 17 5-5 3 3 3-4 5 6"/>',
    square:'<rect x="4" y="4" width="16" height="16" rx="5"/>',
    brush:'<path d="m14 4 5 5-9 9-5-5Zm-9 9c-3 1-2 5-3 7 3 0 7 0 8-2"/>',
    play:'<path d="m7 4 13 8-13 8Z"/>', check:'<path d="m4 12 5 5L20 6"/>',
    settings:'<circle cx="12" cy="12" r="3"/><path d="m9 3-.8 2.6-2 .9-2.5-.8-2 3.5 2 1.8v2l-2 1.8 2 3.5 2.5-.8 2 .9L9 21h4l.8-2.6 2-.9 2.5.8 2-3.5-2-1.8v-2l2-1.8-2-3.5-2.5.8-2-.9L13 3Z"/>'
  };
  const icon = name => '<svg aria-hidden="true" viewBox="0 0 24 24">' + (icons[name] || icons.square) + '</svg>';
  const presets = {
    Violet:{accent:"#A855F7",desc:"Основная тема"},
    Ocean:{accent:"#38BDF8",desc:"Холодная тема"},
    Emerald:{accent:"#34D399",desc:"Зелёная тема"},
    Rose:{accent:"#F472B6",desc:"Розовая тема"}
  };
  const defaults = [
    {name:"YouTube",url:"https://www.youtube.com/"},
    {name:"Discord",url:"https://discord.com/app"},
    {name:"Google",url:"https://www.google.com/"},
    {name:"Notion",url:"https://www.notion.so/"}
  ];
  const collections = {
    Gaming:{icon:"game",color:"#b05cff",links:[
      {name:"Steam",url:"https://store.steampowered.com/"},
      {name:"YouTube",url:"https://www.youtube.com/"},
      {name:"Twitch",url:"https://www.twitch.tv/"},
      {name:"Discord",url:"https://discord.com/app"}]},
    Work:{icon:"work",color:"#a998ff",links:[
      {name:"Notion",url:"https://www.notion.so/"},
      {name:"Gmail",url:"https://mail.google.com/"},
      {name:"Calendar",url:"https://calendar.google.com/"},
      {name:"Google",url:"https://www.google.com/"}]},
    Shopping:{icon:"bag",color:"#e5a0e8",links:[
      {name:"Amazon",url:"https://www.amazon.com/"},
      {name:"ASOS",url:"https://www.asos.com/"},
      {name:"Etsy",url:"https://www.etsy.com/"}]}
  };
  let state = {preferences:{theme:"Violet",accent:"#A855F7",opacity:70,blur:80,radius:20,background:"Theme",icons:"Standard",animations:true},
    shortcuts:null,tabs:[],bookmarks:[],history:[],isPrivate:false};
  let draft, receivedState = false, profile = "Personal", menu = "", expanded = new Set(), allGroups = false, sound = false, libraryView = "bookmarks";
  let dialogAction = null;
  const brand = name => {
    const key = String(name).toLowerCase();
    const logos = {
      discord:'<svg viewBox="0 0 32 32"><path fill="white" d="M25 7a23 23 0 0 0-5-2l-.7 1.5a21 21 0 0 0-6.6 0L12 5a23 23 0 0 0-5 2C3.8 12 3 17 3.5 22a21 21 0 0 0 6 3l1.3-2.2-2-1c4.8 2.2 9.6 2.2 14.4 0l-2 1 1.3 2.2a21 21 0 0 0 6-3C29 16 28 11 25 7ZM11.5 19c-1.3 0-2.3-1.2-2.3-2.7s1-2.7 2.3-2.7 2.3 1.2 2.3 2.7-1 2.7-2.3 2.7Zm9 0c-1.3 0-2.3-1.2-2.3-2.7s1-2.7 2.3-2.7 2.3 1.2 2.3 2.7-1 2.7-2.3 2.7Z"/></svg>',
      google:'<svg viewBox="0 0 48 48"><path fill="#4285F4" d="M43.6 24.5c0-1.5-.1-3-.4-4.5H24v8.5h11a9.5 9.5 0 0 1-4.1 6.2v5.1h6.6c3.9-3.6 6.1-8.8 6.1-15.3Z"/><path fill="#34A853" d="M24 44c5.5 0 10.1-1.8 13.5-4.9l-6.6-5.1c-1.8 1.2-4.1 1.9-6.9 1.9-5.3 0-9.8-3.6-11.4-8.4H5.8v5.3C9.2 39.5 16 44 24 44Z"/><path fill="#FBBC05" d="M12.6 27.5a12 12 0 0 1 0-7V15H5.8a20 20 0 0 0 0 17.8Z"/><path fill="#EA4335" d="M24 12.1c3 0 5.6 1 7.7 3l5.8-5.8C34 6 29.5 4 24 4 16 4 9.2 8.5 5.8 15l6.8 5.5c1.6-4.8 6.1-8.4 11.4-8.4Z"/></svg>',
      twitch:'<svg viewBox="0 0 32 32"><path fill="white" d="M5 3h24v17l-7 7h-6l-4 4v-4H5V3Zm4 4v16h5v4l4-4h5l4-4V7H9Z"/><path fill="white" d="M16 10h3v8h-3zm6 0h3v8h-3z"/></svg>',
      gmail:'<svg viewBox="0 0 32 32"><path fill="#4285f4" d="M3 9h6v17H3z"/><path fill="#34a853" d="M23 9h6v17h-6z"/><path fill="#ea4335" d="m3 9 4-3 9 7 9-7 4 3v5L16 23 3 14Z"/></svg>'
    };
    const glyphs = {youtube:"▶",discord:"◉",google:"G",notion:"N",steam:"◉",twitch:"▣",gmail:"M",calendar:"31",amazon:"a",asos:"asos",etsy:"E",shopping:"◆"};
    return '<span class="brand '+(key in glyphs ? key : "generic")+'">'+(logos[key] || esc(glyphs[key] || String(name).slice(0,1).toUpperCase()))+'</span>';
  };
  function applyVisual(p) {
    const root = document.documentElement;
    const theme = p.theme in presets ? p.theme : "Violet";
    const accent = /^#[0-9a-f]{6}$/i.test(p.accent) ? p.accent : presets[theme].accent;
    const rgb = [1,3,5].map(i=>parseInt(accent.slice(i,i+2),16)).join(",");
    root.style.setProperty("--accent",accent);
    root.style.setProperty("--rgb",rgb);
    root.style.setProperty("--panel","rgba(22,17,40,"+(Math.max(35,Math.min(100,p.opacity))/100)+")");
    root.style.setProperty("--blur",(Math.max(0,Math.min(100,p.blur))*.30)+"px");
    root.style.setProperty("--radius",Math.max(6,Math.min(32,p.radius))+"px");
    const wall = p.background === "Graphite" ? "graphite" : p.background === "Dusk" ? "dusk" : theme.toLowerCase();
    root.style.setProperty("--wall","url("+wall+"-wall."+(["violet","ocean","emerald","rose"].includes(wall)?"png":"jpg")+")");
    document.body.classList.toggle("no-motion",!p.animations);
    document.body.classList.toggle("outline",p.icons === "Outline");
  }
  const menuItem = (action,ic,label,extra="") => '<button data-action="'+action+'" '+extra+'>'+icon(ic)+esc(label)+'</button>';
  function top() {
    return '<header class="top"><div class="relative"><button class="pill" data-action="profile"><span class="dot"></span>'+esc(state.isPrivate?"Приватный":profile)+icon("down")+'</button>'+
      (menu==="profile"?'<div class="menu">'+["Personal",...Object.keys(collections)].map(g=>menuItem("selectProfile","folder",g,'data-value="'+g+'"')).join("")+'</div>':"")+
      '</div><div class="top-actions"><button class="circle" data-action="sound" title="'+(sound?"Выключить":"Включить")+' звук интерфейса">'+icon("sound")+'</button>'+
      '<div class="relative"><button class="circle" data-action="quickThemes" title="Быстрый выбор темы">'+icon("spark")+'</button>'+
      (menu==="themes"?'<div class="menu right theme-pop"><strong>Выбор темы</strong><div class="mini-presets">'+Object.keys(presets).map(n=>
        '<button data-action="quickPreset" data-value="'+n+'" aria-pressed="'+(state.preferences.theme===n)+'"><img src="'+n.toLowerCase()+'-preview.jpg" alt=""><span>'+n+'</span></button>').join("")+
        '</div>'+menuItem("themes","palette","Все настройки темы")+'</div>':"")+
      '</div><div class="relative"><button class="circle" data-action="menu" title="Меню">'+icon("more")+'</button>'+
      (menu==="more"?'<div class="menu right">'+menuItem("themes","palette","Студия тем")+menuItem("browserSettings","settings","Настройки браузера")+menuItem("new","plus","Новая вкладка")+'</div>':"")+
      '</div></div></header>';
  }
  function tile(link,group,i) {
    const wall = ["violet","ocean","emerald","rose"][i%4];
    return '<button class="tile" data-action="open" data-url="'+esc(link.url)+'" data-group="'+esc(group)+'" style="--tile-wall:url('+wall+'-wall.jpg)">'+brand(link.name || link.title)+'<span>'+esc(link.name || link.title)+'</span></button>';
  }
  function groupCard(name) {
    const c = collections[name];
    const opened = state.tabs.filter(t=>t.group===name).map(t=>({name:t.title,url:t.url}));
    const links = [...opened,...c.links].filter((v,i,a)=>a.findIndex(z=>z.url===v.url)===i);
    const expandedNow = !expanded.has(name);
    const shown = allGroups ? links : links.slice(0,3);
    return '<article class="group" style="--stripe:'+c.color+'"><button class="group-head" data-action="collapse" data-group="'+name+'" aria-expanded="'+expandedNow+'">'+
      icon(c.icon)+'<strong>'+name+'</strong><small>'+(opened.length ? opened.length+' '+plural(opened.length,"вкладка","вкладки","вкладок") : links.length+' '+plural(links.length,"ярлык","ярлыка","ярлыков"))+'</small>'+
      '<span class="chevron">'+icon(expandedNow?"down":"forward")+'</span></button>'+
      (expandedNow?'<div class="tiles">'+shown.map((l,i)=>tile(l,name,i)).join("")+
      (!allGroups && links.length>3?'<button class="tile more" data-action="expandAll" data-group="'+name+'">+'+(links.length-3)+'</button>':"")+'</div>':"")+'</article>';
  }
  function plural(n,a,b,c) { return n%100>=11 && n%100<=14?c:n%10===1?a:n%10>=2 && n%10<=4?b:c; }
  function dock() {
    return '<nav class="dock" aria-label="Быстрые действия"><div class="dockpart"><button data-action="bookmarks" title="Закладки">'+icon("bookmark")+
      '</button><button data-action="history" title="История">'+icon("clock")+'</button></div><button class="dockpart ask" data-action="ask">'+icon("spark")+'Спросить</button>'+
      '<div class="dockpart"><button data-action="back" title="Назад">'+icon("left")+'</button><button data-action="forward" title="Вперёд">'+icon("forward")+'</button></div></nav>';
  }
  function home() {
    const shortcuts = state.shortcuts ?? defaults;
    const names = profile === "Personal" ? Object.keys(collections) : [profile];
    return '<main class="shell">'+top()+
      '<section class="hero"><h1 class="wordmark" aria-label="GLASS">GLΛSS</h1><p class="tagline">Browse differently.</p>'+
      '<form class="search" id="search">'+icon("search")+'<input id="query" aria-label="Поиск или адрес" placeholder="Поиск в сети или вопрос…" autocomplete="off">'+
      '<span class="divider"></span><button type="button" class="spark" data-action="ask" title="Спросить в ChatGPT">'+icon("spark")+'</button>'+
      '<button type="button" data-action="voice" title="Голосовой ввод">'+icon("mic")+'</button></form></section>'+
      '<section class="shortcuts" aria-label="Быстрые ссылки">'+shortcuts.map(s=>
        '<button class="shortcut" data-action="open" data-url="'+esc(s.url)+'" data-name="'+esc(s.name)+'"><span class="shortcut-icon">'+brand(s.name)+'</span><span>'+esc(s.name)+'</span></button>').join("")+
      '<button class="shortcut" data-action="addShortcut"><span class="shortcut-icon">'+icon("plus")+'</span><span>Добавить</span></button></section>'+
      '<section class="glass groups"><div class="section-head"><h2>'+icon("folder")+'Вкладки</h2><button class="link" data-action="toggleAll">'+(allGroups?"Свернуть":"Все группы")+icon("right")+'</button></div>'+
      '<div class="group-list">'+names.filter(n=>collections[n]).map(groupCard).join("")+'</div></section>'+dock()+'</main>';
  }
  function setting(ic,label,control) {
    return '<div class="setting">'+icon(ic)+'<label>'+label+'</label>'+control+'</div>';
  }
  function range(key,min,max,unit) {
    return '<input aria-label="'+key+'" type="range" data-pref="'+key+'" min="'+min+'" max="'+max+'" value="'+draft[key]+'"><output id="out-'+key+'">'+draft[key]+unit+'</output>';
  }
  function select(key,options) {
    return '<select aria-label="'+key+'" data-pref="'+key+'">'+Object.entries(options).map(([v,l])=>
      '<option value="'+v+'" '+(draft[key]===v?"selected":"")+'>'+l+'</option>').join("")+'</select>';
  }
  function themes() {
    draft ||= {...state.preferences};
    return '<main class="shell theme-shell"><header class="top"><button class="pill" data-action="home">'+icon("left")+'Главная</button>'+
      '<button class="pill" data-action="browserSettings">'+icon("settings")+'Настройки браузера</button></header>'+
      '<section><h1 class="page-title">Студия тем</h1><p class="sub">Настройте свет, фон и стекло под своё пространство.</p></section>'+
      '<section><h2 class="section-label">Пресеты</h2><p class="sub">Готовые темы для быстрого выбора.</p><div class="presets">'+
      Object.entries(presets).map(([name,p])=>'<button class="preset '+(draft.theme===name?"selected":"")+'" data-action="preset" data-value="'+name+'" aria-pressed="'+(draft.theme===name)+'">'+
        '<img src="'+name.toLowerCase()+'-preview.jpg" alt=""><span class="caption"><strong>'+name+'</strong><small>'+p.desc+'</small></span>'+
        (draft.theme===name?'<span class="check">'+icon("check")+'</span>':"")+'</button>').join("")+'</div></section>'+
      '<section><h2 class="section-label">Пользовательские настройки</h2><p class="sub">Изменения видны сразу. Нажмите «Применить», чтобы сохранить.</p><div class="settings-grid">'+
      setting("palette","Цвет свечения",'<input aria-label="Цвет свечения" type="color" data-pref="accent" value="'+esc(draft.accent)+'">')+
      setting("layers","Непрозрачность панелей",range("opacity",35,100,"%"))+
      setting("blur","Интенсивность размытия",range("blur",0,100,"%"))+
      setting("image","Фон",select("background",{Theme:"Из темы",Dusk:"Закат",Graphite:"Графит"}))+
      setting("square","Скругление карточек",range("radius",6,32,"px"))+
      setting("brush","Стиль иконок",select("icons",{Standard:"Стандартный",Outline:"Контурный"}))+
      setting("play","Анимации",'<input aria-label="Анимации" type="checkbox" data-pref="animations" '+(draft.animations?"checked":"")+'>')+
      '</div></section><div class="actions"><button class="pill" data-action="reset">Сбросить</button>'+
      '<button class="primary" data-action="apply">'+icon("check")+'Применить</button></div></main>';
  }
  function library() {
    const list = state[libraryView] || [];
    return '<main class="shell"><header class="top"><button class="pill" data-action="home">'+icon("left")+'Главная</button></header>'+
      '<h1 class="page-title">Библиотека</h1><div class="actions"><button class="pill" data-action="libraryTab" data-value="bookmarks">'+icon("bookmark")+'Закладки</button>'+
      '<button class="pill" data-action="libraryTab" data-value="history">'+icon("clock")+'История</button></div>'+
      '<section class="library-list">'+(list.length?list.map(b=>'<button class="glass library-row" data-action="open" data-url="'+esc(b.url)+'"><strong>'+esc(b.title)+'</strong><small>'+esc(b.url)+'</small></button>').join(""):'<p class="empty">Здесь пока пусто.</p>')+'</section>'+dock()+'</main>';
  }
  function render() {
    const oldQuery=document.querySelector("#query")?.value;
    applyVisual(page==="themes" && draft ? draft : state.preferences);
    app.innerHTML = page==="home"?home():page==="themes"?themes():library();
    if(oldQuery && document.querySelector("#query")) document.querySelector("#query").value=oldQuery;
  }
  function navigatePage(name) { send("page",{page:name}); }
  function modal(title,fields,submit) {
    const back = document.createElement("div");
    back.className="dialog-back";
    back.innerHTML='<section class="dialog" role="dialog" aria-modal="true" aria-label="'+esc(title)+'"><h2>'+esc(title)+'</h2><form>'+fields+
      '<div class="actions"><button type="button" class="pill" data-action="closeDialog">Отмена</button><button class="primary">Готово</button></div></form></section>';
    app.append(back);
    dialogAction = submit;
    back.querySelector("form").addEventListener("submit",e=>{
      e.preventDefault(); const values=Object.fromEntries(new FormData(e.target)); if(dialogAction(values)!==false) back.remove();
    });
    back.querySelector("input")?.focus();
  }
  function shortcutDialog(existing) {
    modal(existing?"Изменить ярлык":"Новый ярлык",
      '<input name="name" required maxlength="40" placeholder="Название" value="'+esc(existing?.name||"")+'">'+
      '<input name="url" required placeholder="https://example.com" value="'+esc(existing?.url||"")+'">'+
      (existing?'<button type="button" data-action="removeShortcut" class="link">Удалить ярлык</button>':""),
      values=>{
        let url; try { url=new URL(/^https?:\/\//i.test(values.url)?values.url:"https://"+values.url); } catch { return false; }
        if(!["https:","http:"].includes(url.protocol)) return false;
        const items=[...(state.shortcuts??defaults)];
        if(existing) items[items.findIndex(s=>s.url===existing.url)]={name:values.name.trim(),url:url.href};
        else if(items.length<20) items.push({name:values.name.trim(),url:url.href});
        state.shortcuts=items; send("shortcuts",{items}); render();
      });
    if(existing) app.querySelector('[data-action="removeShortcut"]').onclick=()=>{
      const items=(state.shortcuts??defaults).filter(s=>s.url!==existing.url);
      state.shortcuts=items; send("shortcuts",{items}); render();
    };
  }
  function ask() {
    let panel=document.querySelector(".ask-panel");
    if(panel) { panel.remove(); return; }
    panel=document.createElement("section");
    panel.className="ask-panel glass";
    panel.setAttribute("aria-label","Чат Gemini");
    panel.innerHTML='<header><strong>'+icon("spark")+' Ask · Gemini</strong><button class="circle" aria-label="Закрыть">×</button></header>'+
      '<details><summary>Ключ Gemini API</summary><input class="ask-key" type="password" autocomplete="off" placeholder="Ключ сохранится в профиле Windows"><button type="button" class="link save-key">Сохранить ключ</button><button type="button" class="link forget-key">Удалить сохранённый ключ</button></details>'+
      '<div class="ask-messages" aria-live="polite"><p>Задайте вопрос Gemini.</p></div>'+
      '<form><textarea required maxlength="12000" placeholder="Напишите сообщение…"></textarea><button class="primary">Отправить</button></form>';
    document.body.append(panel);
    send("keyStatus");
    panel.querySelector(".save-key").onclick=()=>{
      const input=panel.querySelector(".ask-key");
      if(input.value.trim()) {send("saveKey",{key:input.value});input.value="";}
    };
    panel.querySelector(".forget-key").onclick=()=>send("forgetKey");
    panel.querySelector("header button").onclick=()=>panel.remove();
    const form=panel.querySelector("form"), input=panel.querySelector("textarea"), messages=panel.querySelector(".ask-messages");
    const query=document.querySelector("#query")?.value.trim();
    if(query) input.value=query;
    form.onsubmit=e=>{
      e.preventDefault(); const q=input.value.trim(); if(!q) return;
      const line=document.createElement("p");line.className="user-message";line.textContent=q;messages.append(line);
      input.value="";form.querySelector("button").disabled=true;
      const context=Array.from(messages.querySelectorAll("p")).map(p=>p.textContent).join("\n").slice(-15000);
      send("ask",{question:context,key:panel.querySelector(".ask-key").value});
      panel.querySelector(".ask-key").value="";
    };
    input.focus();
  }
  function playSound() {
    try {
      const ctx=new AudioContext(),o=ctx.createOscillator(),gain=ctx.createGain();
      o.connect(gain);gain.connect(ctx.destination);
      gain.gain.setValueAtTime(.025,ctx.currentTime);
      gain.gain.exponentialRampToValueAtTime(.001,ctx.currentTime+.10);
      o.frequency.value=620;o.start();o.stop(ctx.currentTime+.11);o.onended=()=>ctx.close();
    } catch {}
  }
  document.addEventListener("submit",e=>{
    if(e.target.id==="search") {
      e.preventDefault(); const query=document.querySelector("#query").value.trim();
      if(query) send("navigate",{query,group:profile});
    }
  });
  document.addEventListener("click",e=>{
    const b=e.target.closest("[data-action]");
    if(!b) { if(menu && !e.target.closest(".menu")) {menu="";render();} return; }
    const a=b.dataset.action, g=b.dataset.group, v=b.dataset.value;
    if(sound && a!=="sound") playSound();
    if(a==="closeDialog") { b.closest(".dialog-back")?.remove(); return; }
    if(a==="removeShortcut") return;
    if(a==="profile" || a==="menu") {menu=menu===(a==="profile"?"profile":"more")?"":a==="profile"?"profile":"more"; render(); return;}
    if(a==="quickThemes") {menu=menu==="themes"?"":"themes";render();return;}
    if(a==="quickPreset") {
      state.preferences={...state.preferences,theme:v,accent:presets[v].accent,background:"Theme"};
      send("theme",{preferences:state.preferences});menu="";render();return;
    }
    if(a==="selectProfile") {profile=v;menu="";render();return;}
    if(a==="sound") {
      sound=!sound;
      if(sound) playSound();
      b.title=(sound?"Выключить":"Включить")+" звук интерфейса"; return;
    }
    if(a==="themes" || a==="home") {navigatePage(a);return;}
    if(a==="browserSettings") {menu="";send(a);return;}
    if(a==="new") {send("new",{group:profile});return;}
    if(a==="open") {send("open",{url:b.dataset.url,group:g||profile});return;}
    if(a==="collapse") {expanded.has(g)?expanded.delete(g):expanded.add(g);render();return;}
    if(a==="toggleAll" || a==="expandAll") {allGroups=!allGroups;if(g) expanded.delete(g);render();return;}
    if(a==="addShortcut") {shortcutDialog();return;}
    if(a==="ask") {ask();return;}
    if(a==="voice") {
      const Speech=window.SpeechRecognition||window.webkitSpeechRecognition;
      if(!Speech) {modal("Голосовой ввод",'<p class="sub">Голосовой ввод недоступен в этом движке. Введите запрос вручную.</p><input name="query" required placeholder="Запрос">',v=>send("navigate",{query:v.query}));return;}
      const r=new Speech();r.lang="ru-RU";r.onresult=ev=>{document.querySelector("#query").value=ev.results[0][0].transcript;};
      r.onerror=()=>modal("Голосовой ввод",'<p class="sub">Проверьте разрешение на микрофон или введите запрос.</p><input name="query" required placeholder="Запрос">',v=>send("navigate",{query:v.query}));
      try {r.start();} catch {} return;
    }
    if(a==="bookmarks" || a==="history") {libraryView=a; if(page==="library") render(); else {send("page",{page:"library",view:a});} return;}
    if(a==="libraryTab") {libraryView=v;render();return;}
    if(a==="back" || a==="forward") {send(a);return;}
    if(a==="preset") {draft={...draft,theme:v,accent:presets[v].accent,background:"Theme"};render();return;}
    if(a==="reset") {draft={theme:"Violet",accent:presets.Violet.accent,opacity:70,blur:80,radius:20,background:"Theme",icons:"Standard",animations:true};render();return;}
    if(a==="apply") {state.preferences={...draft};send("theme",{preferences:draft});render();return;}
  });
  document.addEventListener("input",e=>{
    const key=e.target.dataset.pref; if(!key || !draft) return;
    draft[key]=e.target.type==="checkbox"?e.target.checked:e.target.type==="range"?Number(e.target.value):e.target.value;
    const out=document.querySelector("#out-"+key);
    if(out) out.textContent=draft[key]+(key==="radius"?"px":"%");
    applyVisual(draft);
  });
  document.addEventListener("contextmenu",e=>{
    const b=e.target.closest(".shortcut[data-url]"); if(!b) return;
    e.preventDefault();shortcutDialog({name:b.dataset.name,url:b.dataset.url});
  });
  document.addEventListener("keydown",e=>{
    if(e.key==="Escape") {const d=app.querySelector(".dialog-back");if(d)d.remove();else if(menu){menu="";render();}}
  });
  if(bridge) {
    bridge.addEventListener("message",e=>{
      if(e.data?.type==="keyStatus") {
        const panel=document.querySelector(".ask-panel"); if(!panel) return;
        panel.querySelector("details").open=!e.data.configured;
        panel.querySelector(".forget-key").hidden=!e.data.configured;
        return;
      }
      if(e.data?.type==="answer") {
        const panel=document.querySelector(".ask-panel"); if(!panel) return;
        const line=document.createElement("p");line.textContent=e.data.error||e.data.text||"Нет ответа.";
        panel.querySelector(".ask-messages").append(line);
        panel.querySelector("form button").disabled=false;
        if(e.data.error) panel.querySelector("details").open=true;
        line.scrollIntoView({block:"nearest"}); return;
      }
      if(e.data?.type!=="state") return;
      const incoming=e.data;
      incoming.shortcuts=incoming.shortcuts?.map(s=>({name:s.Name??s.name,url:s.Url??s.url}))??null;
      state={...state,...incoming};
      if(page==="themes" && !receivedState) draft={...state.preferences};
      receivedState=true;
      render();
    });
    send("ready");
  }
  if(page==="library") libraryView=new URLSearchParams(location.search).get("view")==="history"?"history":"bookmarks";
  render();
  if(page==="home" && new URLSearchParams(location.search).get("ask")==="1") ask();
})();
