// Run with node --test rally/rules.test.cjs. Load the same inline rules as the offline build.
const test = require('node:test')
const assert = require('node:assert/strict')
const source = require('node:fs').readFileSync(__dirname + '/index.html','utf8')
const {Match, inside, canVolley} = require('node:vm').runInNewContext(
 source.slice(source.indexOf('class Match'), source.indexOf('let match,'))+';({Match,inside,canVolley})')
test('tennis deuce, advantage, game and service change',()=>{
 const m=new Match(false)
 for(let n=0;n<3;n++){m.award(0);m.award(1)}
 assert.equal(m.display(0),40)
 m.award(0);assert.equal(m.display(0),'AD')
 m.award(1);assert.equal(m.display(0),40)
 m.award(1);m.award(1);assert.equal(m.games[1],1);assert.equal(m.server,1)
})
test('double fault and diagonal service',()=>{
 const m=new Match(false)
 m.fault();assert.equal(m.display(1),0);assert.equal(m.second,true)
 m.fault();assert.equal(m.display(1),15);assert.equal(m.right,false)
 assert.ok(inside(false,-4.115,-6.4,true,1))
 assert.ok(!inside(false,1,-4,true,1))
 assert.ok(!inside(false,-2,-6.41,true,1))
})
test('6–6 breaker service order and next set',()=>{
 const m=new Match(false)
 for(let g=0;g<12;g++)for(let i=0;i<4;i++)m.award(g%2)
 assert.equal(m.tie,true)
 for(const server of [0,1,1,0,0,1,1]){assert.equal(m.server,server);m.award(0)}
 assert.equal(m.sets[0],1);assert.equal(m.server,1)
 for(let n=0;n<24;n++)m.award(0)
 assert.equal(m.winner,0)
})
test('pickleball side-out, odd/even and win by two',()=>{
 const m=new Match(true)
 m.award(1);assert.equal(m.server,1);assert.equal(m.pts[1],0)
 m.award(1);assert.equal(m.right,false)
 m.pts=[10,10];m.award(1);assert.equal(m.winner,null)
 m.award(0);assert.equal(m.pts[0],10);assert.equal(m.server,0)
 m.award(0);m.award(0);assert.equal(m.winner,null);m.award(0);assert.equal(m.winner,0)
})
test('pickleball kitchen line, two-bounce, legal rally and tennis return',()=>{
 assert.ok(!inside(true,-1,-2.13,true,1))
 assert.ok(inside(true,-1,-2.13,false,1))
 assert.ok(inside(true,-3.05,-6.705,true,1))
 assert.ok(!canVolley(true,1,4)&&!canVolley(true,2,4))
 assert.ok(!canVolley(true,3,2.13)&&canVolley(true,3,2.14))
 assert.ok(!canVolley(false,1,4)&&canVolley(false,2,4))
})
test('doubles alleys count on returns but never on serves',()=>{
 assert.equal(inside(false,-5,5,false,1,true),true)
 assert.equal(inside(false,-5,5,true,1,true),false)
 assert.equal(inside(false,-5,5,false,1,false),false)
 assert.equal(inside(true,-5,5,false,1,true),false)
})
test('depth and lateral sampling skip the last landing band',()=>{
 const vary=require('node:vm').runInNewContext(
  source.slice(source.indexOf('function vary('),source.indexOf('function fly('))+';vary')
 for(const [lo,hi,gap] of [[2.7,8.8,1.4],[2.8,5.2,.65],[-.78,.78,.19],[.28,.77,.13]]){
  let prev=lo
  for(let i=0;i<500;i++){
   const x=vary(lo,hi,prev,gap)
   assert.ok(x>=lo&&x<=hi&&Math.abs(x-prev)>=gap-1e-10)
   prev=x
  }
 }
})
test('broadcast keeps server, second serve, big points and set result distinct',()=>{
 const context={match:new Match(false),short:false}
 const {serveText,situation}=require('node:vm').runInNewContext(
  source.slice(source.indexOf('function situation()'),source.indexOf('function update()'))+';({serveText,situation})',context)
 const m=context.match
 assert.equal(serveText(),'我方右区一发')
 m.fault();assert.equal(serveText(),'我方右区二发')
 m.fault();assert.equal(serveText(),'我方左区一发')
 m.award(1);m.award(1);assert.equal(situation(),'破发点')
 for(let n=0;n<3;n++)m.award(0)
 assert.equal(situation(),'平分')
 m.award(0);assert.equal(situation(),'局点')
 m.games[0]=5;assert.equal(situation(),'盘点')
 m.sets[0]=1;assert.equal(situation(),'赛点')
 m.award(0);assert.equal(situation(),'全场结束');assert.equal(m.lastSet,'6 – 0')
 context.match=new Match(true);context.short=true;context.match.award(1)
 assert.equal(serveText(),'对方右区发球')
})
test('court and all 16 silhouettes share a metre scale in both cameras',()=>{
 const env={S:33,depth:.031,angle:1.02,tilt:.4,animal:0}
 const {metres,P,playerSize,headTop}=require('node:vm').runInNewContext(
  source.slice(source.indexOf('const tennis='),source.indexOf('function edge('))+
  source.slice(source.indexOf('function perspective('),source.indexOf('// Rally coordinates'))+
  source.slice(source.indexOf('const headTop='),source.indexOf('function player('))+
  ';({metres,P,playerSize,headTop})',env)
 for(const short of [true,false])for(const baseline of [true,false]){
  Object.assign(env,{short,baseline})
  const units=metres()
  assert.ok(Math.abs(units.x*10-(short?6.10:10.97))<1e-9)
  assert.ok(Math.abs(units.z*20-(short?13.41:23.77))<1e-9)
  for(let animal=0;animal<16;animal++)for(const z of [-10,0,10]){
   env.animal=animal
   const pixels=playerSize(z,0)*(116-headTop[animal])/.68
   const perMetre=P(0,z)[1]-P(0,z,1)[1]
   assert.ok(Math.abs(pixels/perMetre-1.7)<1e-9)
  }
 }
})
