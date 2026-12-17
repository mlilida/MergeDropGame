// Run with Node.js: node Tools/compose.cjs [output directory]
// Original score and synthesis. No dependencies or sampled audio.
const fs = require('node:fs'), path = require('node:path');
const root = process.argv[2] || path.join(__dirname, '../MergeDropGame/Assets/Audio');
const rate = 44100, tau = Math.PI * 2, beat = 60 / 112.5;
const hz = key => 440 * 2 ** ((key - 69) / 12);
let seed = 43;
const noise = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 2147483648 - 1;
function sound(seconds, stereo = false) {
    const length = Math.round(seconds * rate);
    const channels = Array.from({length: stereo ? 2 : 1}, () => new Float64Array(length));
    function add(at, duration, gain, wave, pan = 0) {
        const start = Math.round(at * rate), count = Math.round(duration * rate);
        for (let i = 0; i < count; i++) {
            const t = i / rate, u = i / count;
            const env = Math.min(1, t / .003, (duration - t) / .012);
            const value = gain * wave(t, u) * env;
            const j = (start + i) % length;
            channels[0][j] += value * (1 - pan);
            if (stereo) channels[1][j] += value * (1 + pan);
        }
    }
    function note(at, key, duration, gain, pan = 0, type = 'wood') {
        add(at, duration, gain, (t, u) => {
            const a = tau * hz(key) * t;
            if (type === 'bass') return (Math.sin(a) + .26*Math.sin(2*a)) * Math.exp(-3*u);
            if (type === 'pad') return Math.sin(Math.PI*u)**2 * (Math.sin(a)+.3*Math.sin(2.002*a));
            return Math.sin(a)*Math.exp(-4.4*u) + .28*Math.sin(2*a)*Math.exp(-8*u)
                 + .24*Math.sin(3.98*a)*Math.exp(-22*u) + .08*Math.sin(5.43*a)*Math.exp(-45*u);
        }, pan);
    }
    function bubble(at, from, to, duration, gain) {
        add(at, duration, gain, (t,u) => {
            const a = tau * (to*t + (from-to)*duration*(1-Math.exp(-5*u))/5);
            return (Math.sin(a)+.14*Math.sin(2*a))*Math.exp(-3.4*u);
        });
    }
    return {channels,add,note,bubble};
}
function save(name, s, peak) {
    const ch = s.channels.length, n = s.channels[0].length;
    const wav = Buffer.alloc(44 + 2*n*ch);
    wav.write('RIFF'); wav.writeUInt32LE(wav.length-8,4); wav.write('WAVEfmt ',8);
    wav.writeUInt32LE(16,16); wav.writeUInt16LE(1,20); wav.writeUInt16LE(ch,22);
    wav.writeUInt32LE(rate,24); wav.writeUInt32LE(rate*2*ch,28);
    wav.writeUInt16LE(2*ch,32); wav.writeUInt16LE(16,34); wav.write('data',36); wav.writeUInt32LE(n*ch*2,40);
    let max = 0;
    for (const c of s.channels) for (const x of c) max = Math.max(max,Math.abs(x));
    for (let i=0;i<n;i++) for (let k=0;k<ch;k++)
        wav.writeInt16LE(Math.round(32767*peak*s.channels[k][i]/max),44+2*(i*ch+k));
    const file = path.join(root,name+'.wav');
    fs.mkdirSync(path.dirname(file),{recursive:true});
    fs.writeFileSync(file,wav);
}
// Each bar has a bass root, voicing, and eight slightly swung eighth notes.
const bars = [
 [36,[52,55,59,62],[76,79,81,0,79,76,0,72]],
 [45,[52,55,60,64],[0,76,74,72,0,69,72,0]],
 [41,[53,57,60,64],[69,72,76,0,77,76,72,0]],
 [43,[53,57,59,62],[74,0,71,74,0,79,0,0]],
 [36,[52,55,59,62],[76,79,81,0,84,0,79,76]],
 [40,[50,55,59,64],[0,74,76,79,0,71,0,0]],
 [38,[53,57,60,64],[69,0,72,74,77,0,76,0]],
 [43,[53,55,59,62],[74,0,0,71,72,0,0,0]],
 [41,[52,57,60,65],[81,0,0,79,76,77,0,72]],
 [40,[52,55,59,62],[79,0,76,0,0,74,71,0]],
 [38,[53,57,60,64],[77,0,0,76,72,74,0,69]],
 [43,[53,55,59,62],[71,74,0,79,0,0,74,0]],
 [45,[52,55,60,64],[76,79,81,0,84,83,81,0]],
 [41,[53,57,60,64],[79,0,76,0,77,0,72,0]],
 [38,[53,57,60,64],[74,77,0,76,0,72,69,0]],
 [43,[53,57,59,62],[71,0,74,0,79,0,0,72]]
];
const song = sound(bars.length*4*beat,true);
bars.forEach(([root,chord,melody],bar)=>{
    const t=bar*4*beat;
    melody.forEach((key,i)=>{
        if (!key) return;
        const at=t+(i*.5+(i%2)*.045)*beat;
        song.note(at,key,.57,i%2?.48:.61,-.12);
        song.note(at+.75*beat,key,.41,.082,.48);
    });
    chord.forEach((key,i)=>{
        song.note(t,key,beat*4,.048,i%2?.44:-.44,'pad');
        for(const b of [.56,2.56]) song.note(t+b*beat+.012*i,key,.36,.123,.24);
    });
    song.note(t,root,.81,.43,0,'bass');
    song.note(t+beat*2,root+7,.54,.29,0,'bass');
    if(bar%2===0) song.note(t+3.54*beat,root+12,.28,.17,0,'bass');
    for(const b of [0,2])song.bubble(t+b*beat,128,58,.18,.31);
    for(const b of [1,3]){
        song.add(t+b*beat,.09,.11,(t,u)=>noise()*Math.exp(-6*u),-.24);
        song.note(t+b*beat,73,.078,.075,.15);
    }
    for(const b of [.55,1.55,2.55,3.55]){
        let last=0;
        song.add(t+b*beat,.08,.041,(t,u)=>{const x=noise(),y=x-last;last=x;return y*Math.exp(-5*u)},.35);
    }
});
// A short cross-channel room reflection. Ring indexing keeps tails at the loop boundary.
const dry=song.channels.map(c=>c.slice());
song.channels.forEach((c,k)=>{for(let i=0;i<c.length;i++)for(const [lag,g] of [[2153,.084],[3231,.056],[5347,.036]])
    c[i]+=dry[1-k][(i-lag+c.length)%c.length]*g;});
save('BGM/GraphPaperHop',song,.36);

function effect(name,duration,peak,build){
    const s=sound(duration);build(s);save('SFX/'+name,s,peak);
}
effect('Drop',.118,.38,s=>s.bubble(0,690,233,.118,1));
effect('Merge',.26,.43,s=>{s.bubble(0,300,530,.145,.85);s.bubble(.066,465,790,.194,1);});
effect('Click',.063,.26,s=>{s.note(0,84,.063,1);s.bubble(0,515,365,.045,.6);});
// Descending minor phrase, followed by a low impact and short echoes.
effect('GameOver',3.35,25100/32767,s=>{
    const samples = s.channels[0];
    function hit(start, frequency, gain, decay, bend) {
        for (let i=Math.round(start*rate); i<samples.length; i++) {
            const t = i/rate-start;
            const p = tau*frequency*(t+bend*.26*(1-Math.exp(-t/.26)));
            const tone = Math.sin(p)+.28*Math.sin(2.004*p)*Math.exp(-4*t)
                +.16*Math.sin(3.01*p)*Math.exp(-8*t)+.095*Math.sin(5.03*p)*Math.exp(-15*t);
            samples[i] += gain*(1-Math.exp(-t*90))*Math.exp(-t/decay)*tone;
        }
    }
    for (const [start,hz] of [[0,293.66],[.31,261.63],[.66,220],[1.02,174.61],[1.44,146.83]])
        hit(start,hz,.34,.46,.025);
    hit(0,146.83,.13,.82,.005);
    hit(.66,110,.17,.53,.01);
    hit(1.44,73.416,.31,.77,.06);
    hit(1.47,87.31,.13,.7,.015);
    for (let i=0; i<samples.length; i++) {
        for (const delay of [3911,6229,8353])
            if (i>=delay) samples[i]+=.18*samples[i-delay];
        samples[i]*=Math.min(1,(samples.length-1-i)/16000);
    }
});
effect('Record',1.01,.43,s=>{
    [72,76,79,84,88].forEach((key,i)=>s.note(.105*i,key,.56,1));
    [72,76,79].forEach(key=>s.note(.42,key,.59,.5));
});
effect('Expand',.51,.38,s=>[60,64,67,72].forEach((key,i)=>s.bubble(i*.092,hz(key)*.82,hz(key),.23,1)));
effect('Shake',.64,.34,s=>{
    for(let i=0;i<6;i++){
        let low=0;
        s.add(i*.1,.136,.7,(t,u)=>{low+=.23*(noise()-low);return low*Math.sin(Math.PI*u)**2;});
        s.bubble(.018+i*.1,i%2?230:350,i%2?330:185,.086,.43);
    }
});
// High-tier showcase: a soft low thump, a rising wood arpeggio, then a held bright chord.
effect('Showcase',1.05,.42,s=>{
    s.bubble(0,190,70,.3,1);
    [60,64,67,72,76].forEach((key,i)=>s.note(.05+.065*i,key,.5,.7));
    [72,76,79,84].forEach(key=>s.note(.38,key,.66,.42,0,'pad'));
});
// Container expansion: five alternating hammer knocks across the 1.2 s widening, the last one heavier.
effect('Construct',1.3,.4,s=>{
    for(let i=0;i<5;i++){
        const at=i*.24, last=i===4;
        s.note(at,i%2?50:45,last?.3:.16,last?1:.75);
        s.bubble(at,1900,850,.035,last?.7:.5);
    }
});
