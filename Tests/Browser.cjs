// Exercise the actual bundled spin handler with a controlled clock, RNG and minimal DOM.
const vm = require('node:vm');
const assert = require('node:assert/strict');
const html = require('node:fs').readFileSync('Build/WebGL/index.html','utf8');
const script = html.split('<script>')[1].split('</script>')[0];
const elements = {};
const element = () => ({
  style:{}, prepend(){}, append(){}, setAttribute(){}, classList:{ toggle(){} },
  getContext(type){ return type==='webgl' ? null : {
    clearRect(){}, drawImage(){}, save(){}, beginPath(){}, rect(){}, clip(){}, restore(){}
  }; }
});
let frame, result;
const context = vm.createContext({
  window:{ addEventListener(){} }, innerWidth:1120, innerHeight:660,
  document:{ querySelector:key=>elements[key]??=element(), createElement:element },
  Image:class { async decode() {} }, console,
  performance:{ now:()=>0 }, requestAnimationFrame:fn=>frame=fn,
  crypto:{ getRandomValues:()=>result }
});
vm.runInContext(script,context);
setImmediate(()=>{
  const spin = elements['#spin'];
  for(let n=0;n<64;n++){
    vm.runInContext('credits=40;free=0;',context);
    result = [n>>4,(n>>2)&3,n&3];
    spin.onclick();
    elements['#lever'].onclick();
    assert.equal(spin.disabled,true);
    assert.equal(elements.strong.textContent,39);
    frame(1000);
    assert.equal(spin.disabled,true);
    frame(2000);
    const award = ({0:24,21:6,42:10,63:16})[n]||0;
    assert.equal(elements.strong.textContent,39+award);
    assert.equal(spin.textContent,n===0?'FREE SPIN':'SPIN');
    assert.equal(spin.disabled,false);
  }
  vm.runInContext('credits=1;free=0;',context);
  result = [1,2,3];
  spin.onclick();
  frame(2000);
  assert.equal(spin.textContent,'PLAY AGAIN');
  spin.onclick();
  assert.equal(elements.strong.textContent,40);
  assert.equal(spin.textContent,'SPIN');
  console.log('PASS: browser bundle, 64 outcomes, bonus indicator, lockout and restart');
});
