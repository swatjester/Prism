const fs=require('fs'),assert=require('assert');
const script=fs.readFileSync('source/Editor.html','utf8').split('<script>')[1].split('</script>')[0];
const data=JSON.stringify({Version:6,Rules:JSON.parse(fs.readFileSync('tests/legacy.json')),Gradients:[]});
const nodes={};
class Element{
 constructor(){this.children=[];this.options=[];this.value='';this.style={};this.dataset={}}
 add(o){this.options.push(o)}
 replaceChildren(){this.children=[]}
 append(...args){this.children.push(...args.filter(x=>typeof x==='object'))}
 checkValidity(){return true}
}
const Option=class{constructor(n,v=n){this.value=v}};
const document={getElementById:id=>nodes[id]??=new Element(),createElement:()=>new Element()};
const window=globalThis;
let writes=0,picks=0,disk='';
window.showSaveFilePicker=async()=>{picks++;return {isSameEntry:async other=>false,name:'GeniePrism.json',getFile:async()=>new Blob([disk]),createWritable:async()=>({write:async d=>{disk=d;writes++},close:async()=>{}})}};
const confirm=()=>true;
nodes.templateDialog={showModal(){},close(){}};
eval(script+`
(async()=>{
 assert.equal(templates().length,123);
 assert.equal($('extras').children.length,123);
 assert.equal(matchTemplates('rose-GO')[0].Name,'Rose Gold');
 assert.equal(matchTemplates('gold')[0].Name,'Gold');
 assert.equal(matchTemplates('KAHURST')[0].Name,"Ka'hurst");
 assert.equal(matchTemplates('katamba black')[0].Name,'Katamba-black');
 assert.equal(matchTemplates('xyzzzy').length,0);
 assert.equal(matchTemplates('gold',[...templates(),{id:'user:Gold',Name:'Gold'}])[0].id,'user:Gold');
 const draftBefore=JSON.stringify(rules);
 $('templateSearch').value='white gold';$('templateSearch').oninput();
 assert.equal($('extras').children.length,1);
 $('family').value='Gems';palettes();assert.equal($('extras').children.length,0);
 $('family').value='';$('templateSearch').value='';palettes();
 assert.equal(JSON.stringify(rules),draftBefore);
 console.log('Template search, custom precedence, punctuation and category filters passed');
 for(const [family,count] of Object.entries({Metals:33,Woods:8,Gems:22,Fabrics:12,Colors:5,Effects:4,Runestones:28})){
  $('family').value=family;palettes();assert.equal($('extras').children.length,count);
  for(const name of Object.keys(materials[family])){
   const p=templates().find(t=>t.Name===name);
   assert(valid({Text:'example',Window:'main',Colors:p.Colors,Background:p.Background}));
   assert.equal(suggest('a pale red '+name.toUpperCase()+' ornament'),name);
  }
 }
 $('family').value='';palettes();
 assert.equal(suggest('a ka’hurst riste'),"Ka'hurst");
 assert.equal(suggest('a steel ring set with shadow emeralds'),'Shadow Emerald');
 assert.equal(suggest('a silversteelwork piece'),undefined);
 assert.equal(suggest('a blued-steel axe'),'Blued Steel');
 assert.deepEqual(materialHits('a rose-gold ring with white gold and gold beads'),['Rose Gold','White Gold','Gold']);
 assert.deepEqual(materialHits('a white gold pin'),['White Gold']);
 assert.deepEqual(materialHits('a silver jadeite gwethdesuan'),['Silver','Jadeite']);
 assert.deepEqual(materialHits('a farandine sling with ironwood and moonstones'),['Farandine','Ironwood','Moonstone']);
 assert.deepEqual(materialHits('a moonsilver pin with kyanites'),['Moonsilver','Kyanite']);
 assert.deepEqual(materialHits('a goldfish with coppery fins'),[]);
 for(const a of ['mist','misty'])for(const b of ['grey','gray'])for(const gap of [' ','-'])
  assert.equal(suggest('a '+a+gap+b+' cloak'),'Mist Grey');
 for(const name of ['Katamba-black','Xibar-blue','Yavash-red']){
  assert.equal(suggest(name.replace('-',' ')+' silk'),name);
  assert.equal(suggest(name+' silk'),name);
 }
 assert.deepEqual(materialHits('misty gray ironwood with Xibar-blue stones'),['Mist Grey','Ironwood','Xibar-blue']);
 assert.deepEqual(materialHits('a mistwood greyling with xibarite'),['Mistwood','Xibarite']);
 assert.equal(suggest('an ironwood staff'),'Ironwood');
 assert.deepEqual(materialHits('an icy knife wreathed in flames'),['Ice','Flames']);
 assert.deepEqual(materialHits('a flame-bladed sword with black diamonds'),['Flames','Black Diamond']);
 assert.deepEqual(materialHits('a lightning amethyst flask'),['Lightning Amethyst']);
 assert.deepEqual(materialHits('a blood-red lightning bolt'),['Blood','Lightning']);
 assert.deepEqual(materialHits('ice and bloodwood with icesteel'),['Ice','Bloodwood','Icesteel']);
 assert.deepEqual(materialHits('an ice-blue celestite runestone'),['Celestite','Ice']);
 assert.equal(suggest('a blue iheaneu’a runestone'),"Iheaneu'a");
 for(const n of runeNames)assert.equal(suggest('a silver '+n+' runestone').toLowerCase(),n);
 const mixed='a tyrium-tipped gloomwood spear with black penhetite';
 assert.deepEqual(materialHits(mixed),['Tyrium','Gloomwood','Penhetite']);
 assert.deepEqual(materialHits('a watersilk bag with cambrinth beads'),['Watersilk','Cambrinth']);
 const own={Name:'telothian',Colors:['#121212'],Background:''};
 assert.strictEqual(suggestions('telothian',namedTemplates([...templates(),own]))[0],own);
 const hidden=namedTemplates(templates().filter(t=>t.Name!=='Tyrium'));
 assert.equal(suggestions(mixed,hidden)[0].Name,'Gloomwood');
 console.log('102 material, color and effect matches, category filters, custom precedence and mixed suggestions passed');
 loadSaved(data);
 const before=JSON.stringify(rules);
 $('newTemplate').onclick();$('templateName').value='Midnight';
 $('templateBg').checked=true;$('templateColor').value='#ffeeee';$('templatePlus').onclick();
 $('updateTemplate').onclick();assert.equal(templates().length,124);
 assert.equal(custom[0].Colors.length,4);
 openTemplate(templates().find(p=>p.Name==='Midnight'));$('templateName').value='Twilight';$('updateTemplate').onclick();
 assert.equal(custom[0].Name,'Twilight');
 openTemplate(templates()[0]);$('deleteTemplate').onclick();assert.equal(templates().length,123);
 openTemplate(templates().find(p=>p.Name==='Fire'));swatches=['#abcdab'];$('updateTemplate').onclick();
 assert.equal(templates().length,123);assert.equal(templates().find(p=>p.Name==='Fire').Colors[0],'#abcdab');
 await save('save');loadSaved(disk);
 assert.equal(templates().length,123);assert.equal(custom[0].Background,'#ffeeee');
 assert.equal(JSON.stringify(rules),before);
 openTemplate(templates().find(p=>p.Name==='Twilight'));$('deleteTemplate').onclick();
 $('restoreTemplates').onclick();assert.equal(templates().length,123);
 assert.equal(templates().find(p=>p.Name==='Fire').Colors[0],'#abcdab');
 assert.equal(JSON.stringify(rules),before);
 const cookie=templates().find(p=>p.Name==='Cookies & Cream');
 assert(cookie.Sharp&&cookie.Background==='#79746F');
 assert.equal(templates().filter(p=>p.Sharp).length,1);
 for(const q of [8,16,32,0]){
  $('quality').value=q;
  const el=new Element();
  paint(el,'abcdefghij'.repeat(10),cookie.Colors,cookie.Background,true);
  const allowed=cookie.Colors.map(c=>'rgb('+[1,3,5].map(i=>parseInt(c.slice(i,i+2),16)).join()+')');
  assert(el.children.every(c=>allowed.includes(c.style.color)));
 }
 openTemplate(templates().find(p=>p.Name==='Glacier'));
 $('templateSharp').checked=true;$('templateSharp').onchange();$('updateTemplate').onclick();
 edit(1);$('preset').value='user:Glacier';$('preset').onchange();$('commit').onclick();
 assert(rules[1].Sharp);await save('save');loadSaved(disk);
 assert(templates().find(p=>p.Name==='Glacier').Sharp&&rules[1].Sharp);
 edit(1);assert($('sharp').checked);
 $('sharp').checked=false;$('sharp').onchange();$('commit').onclick();
 assert(!rules[1].Sharp&&templates().find(p=>p.Name==='Glacier').Sharp);
 assert(!valid({...rules[1],Sharp:'false'}));
 assert(!checkNames([{...cookie,Sharp:1}]));
 console.log('123 templates, create, rename, backing, edit, delete, restore, reload and item preservation passed');
})()`);
