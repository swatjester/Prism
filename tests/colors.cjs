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
eval(script+`
$('filter').value='all';
rows=['a silver ring','a silver ring','a silver spoon','a ring','a silver ringlet'].map(text=>({text,name:'A',path:'bag',key:'Silver'}));
custom=[{Name:'Telothian',Colors:['#123456','#ABCDEF'],Background:'#ffffff'}];
rules=[{Text:'silver ring',WholePhrase:true,Window:'main',Colors:[...custom[0].Colors],Background:'#ffffff',Brief:'a ring',AllowShort:true}];
draw();
const row=i=>$('items').children[i],meta=i=>row(i).children.at(-1).textContent;
for(const i of [0,1,3]){
 assert(meta(i).includes('Telothian · Game'));
 const letters=row(i).children[0].children;
 assert.equal(letters[0].style.color,'rgb(18,52,86)');
 assert.equal(letters.at(-1).style.color,'rgb(171,205,239)');
 assert.equal(letters[0].style.backgroundColor,'#ffffff');
}
for(const i of [2,4])assert(meta(i).includes('Suggested · Silver'));
row(3).onclick();assert.equal(index,0);
$('items').scrollTop=33;
rules[0].Colors=['#000000'];draw();assert.equal($('items').scrollTop,33);
assert.equal(row(0).children[0].children[0].style.color,'rgb(0,0,0)');
rules=[];draw();assert(meta(0).includes('Suggested · Silver'));
console.log('Catalog gradients, repeated rows, boundaries, brief, backing, scroll, edit and removal passed');
`);
