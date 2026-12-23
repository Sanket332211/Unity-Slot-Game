// WebGL companion for environments without the Unity Editor.
const $ = selector => document.querySelector(selector);
const canvas = $('canvas');
const names = ['Seven','Cherries','Bell','Bar'];
const awards = [24,6,10,16];
const rows = [];
let credits = 40, free = 0, stops = [1,0,2], busy = false, muted = false, audio;
let renderer;

function resize() {
  $('main').style.transform = 'scale(' + Math.min(innerWidth/1120, innerHeight/660) + ')';
}
resize();
window.addEventListener('resize',resize);
for (let i=0;i<85;i++) {
  const star = document.createElement('i');
  star.style.cssText = 'position:absolute;background:#595392';
  star.style.width = star.style.height = (1+i%3)+'px';
  star.style.left = i*173%1120+'px';
  star.style.top = i*113%660+'px';
  $('main').prepend(star);
}
for (const id of [0,3,2,1]) {
  const row = document.createElement('div');
  row.className = 'row';
  row.innerHTML = '<div>'+('<img alt="'+names[id]+'" src="'+art[id+2]+'">').repeat(3)+'</div>+'+awards[id];
  $('section').append(row);
  rows[id] = row;
}

// Sprite quads in cabinet pixels. Each reel is clipped to its own glass window.
function createRenderer(images) {
  const gl = canvas.getContext('webgl',{alpha:true,premultipliedAlpha:true});
  if (!gl) {
    const ctx = canvas.getContext('2d');
    return {
      clear(){ ctx.clearRect(0,0,816,624); },
      draw(id,x,y){ ctx.drawImage(images[id],x,y); },
      clip(x){ ctx.save(); ctx.beginPath(); ctx.rect(x,246,108,210); ctx.clip(); },
      end(){ ctx.restore(); }
    };
  }
  const program = gl.createProgram();
  function shader(type, source) {
    const s = gl.createShader(type);
    gl.shaderSource(s,source);
    gl.compileShader(s);
    if (!gl.getShaderParameter(s,gl.COMPILE_STATUS)) throw Error(gl.getShaderInfoLog(s));
    gl.attachShader(program,s);
  }
  shader(gl.VERTEX_SHADER,`
    attribute vec2 point;
    uniform vec4 rect;
    varying vec2 uv;
    void main(){
      uv = point;
      vec2 p = rect.xy + point * rect.zw;
      gl_Position = vec4(p / vec2(408.,-312.) + vec2(-1.,1.),0.,1.);
    }`);
  shader(gl.FRAGMENT_SHADER,`
    precision mediump float;
    varying vec2 uv;
    uniform sampler2D sprite;
    void main(){ gl_FragColor = texture2D(sprite,uv); }`);
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program,gl.LINK_STATUS)) throw Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([0,0,1,0,0,1,1,1]),gl.STATIC_DRAW);
  const point = gl.getAttribLocation(program,'point');
  gl.enableVertexAttribArray(point);
  gl.vertexAttribPointer(point,2,gl.FLOAT,false,0,0);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,true);
  gl.enable(gl.BLEND);
  gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
  const rect = gl.getUniformLocation(program,'rect');
  const textures = images.map(img=>{
    const tex = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D,tex);
    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
    for (const key of [gl.TEXTURE_MIN_FILTER,gl.TEXTURE_MAG_FILTER])
      gl.texParameteri(gl.TEXTURE_2D,key,gl.NEAREST);
    for (const key of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])
      gl.texParameteri(gl.TEXTURE_2D,key,gl.CLAMP_TO_EDGE);
    return tex;
  });
  return {
    clear(){ gl.clear(gl.COLOR_BUFFER_BIT); },
    draw(id,x,y){
      gl.bindTexture(gl.TEXTURE_2D,textures[id]);
      gl.uniform4f(rect,x,y,images[id].width,images[id].height);
      gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
    },
    clip(x){ gl.enable(gl.SCISSOR_TEST); gl.scissor(x,168,108,210); },
    end(){ gl.disable(gl.SCISSOR_TEST); }
  };
}

function draw(positions, seconds=0) {
  renderer.clear();
  renderer.draw(0,0,0);
  renderer.draw(1,0,Math.round(185*Math.sin(Math.PI*Math.min(1,seconds/.52))));
  positions.forEach((p,i)=>{
    const x = 229+130*i, whole = Math.floor(p);
    renderer.clip(x);
    for(let j=-2;j<=2;j++)
      renderer.draw(2+(whole-j+4)%4,x+6,Math.round(303+96*(j+p-whole)));
    renderer.end();
  });
}

function tone(frequency, duration=.09) {
  if (muted || !window.AudioContext) return;
  audio ??= new AudioContext();
  const oscillator = audio.createOscillator(), gain = audio.createGain();
  oscillator.connect(gain).connect(audio.destination);
  oscillator.frequency.value = frequency;
  gain.gain.value = .15;
  gain.gain.exponentialRampToValueAtTime(.001,audio.currentTime+duration);
  oscillator.start();
  oscillator.stop(audio.currentTime+duration);
}

function refresh(message, win=-1) {
  $('strong').textContent = credits;
  $('output').textContent = message;
  $('#spin').disabled = $('#lever').disabled = busy;
  $('#spin').textContent = busy ? 'SPINNING...' : free ? 'FREE SPIN' : credits ? 'SPIN' : 'PLAY AGAIN';
  $('footer span').textContent = free ? free+' FREE LEFT' : '1 CREDIT / SPIN';
  rows.forEach((row,id)=>row.classList.toggle('win',id===win));
  canvas.setAttribute('aria-label',busy?'Reels spinning':stops.map(id=>names[id]).join(', '));
}

function spin() {
  if (busy || !renderer) return;
  if (!free && !credits) {
    credits = 40;
    stops = [1,0,2];
    draw(stops);
    refresh('MATCH THREE TO WIN');
    return;
  }
  busy = true;
  if (free) free--; else credits--;
  refresh('GOOD LUCK!');
  tone(308);
  const targets = Array.from(crypto.getRandomValues(new Uint8Array(3)),byte=>byte%4);
  const start = performance.now();
  const stopped = [false,false,false];
  function frame(now) {
    const elapsed = Math.max(0,(now-start)/1000);
    const positions = stops.map((from,i)=>{
      const t = Math.min(1,elapsed/(1.25+.32*i));
      if (t===1 && !stopped[i]) {
        tone(440+110*i);
        stopped[i] = true;
      }
      const distance = (3+i)*4+(targets[i]-from+4)%4;
      return from+distance*t*t*(3-2*t);
    });
    draw(positions,elapsed);
    if (!stopped[2]) return requestAnimationFrame(frame);
    busy = false;
    stops = targets;
    const win = stops.every(id=>id===stops[0]) ? stops[0] : -1;
    if (win>=0) {
      credits += awards[win];
      if (win===0) free+=2;
      tone(880,.55);
    }
    refresh(win>=0?'+'+awards[win]+' CREDITS':credits||free?'NO MATCH':'OUT OF CREDITS',win);
  }
  requestAnimationFrame(frame);
}

$('#spin').onclick = $('#lever').onclick = spin;
$('#sound').onclick = ()=>{
  muted = !muted;
  $('#sound').textContent = muted?'SOUND OFF':'SOUND ON';
};
window.addEventListener('keydown',event=>{
  if (event.repeat || event.altKey || event.ctrlKey || event.metaKey) return;
  if (event.code==='Space') { event.preventDefault(); spin(); }
  if (event.code==='KeyM') $('#sound').click();
});
Promise.all(art.map(async url=>{
  const img = new Image();
  img.src = url;
  await img.decode();
  return img;
})).then(images=>{
  renderer = createRenderer(images);
  draw(stops);
  refresh('MATCH THREE TO WIN');
}).catch(error=>{ $('output').textContent = 'LOAD ERROR'; console.error(error); });
