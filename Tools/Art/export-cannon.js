// Run with the same @resvg/resvg-js installation as export-aris.js.
const {Resvg} = require('@resvg/resvg-js')
const fs = require('fs')
const path = require('path')
const output = path.join(__dirname, '../../Assets/Art/Range')
const read = name => fs.readFileSync(path.join(__dirname, name + '.svg'), 'utf8')
const write = (name, svg) => fs.writeFileSync(path.join(output, name+'.png'), new Resvg(svg).render().asPng())

write('Railgun', read('HeavyRail'))
const arms = read('CarryArms')
for (const [name, x, w] of [['Sleeve',0,128], ['Forearm',128,96], ['Fist',224,128]]) {
    const header = arms.slice(0, arms.indexOf('</defs>') + 7)
        .replace('width="352"', 'width="'+w+'"').replace('0 0 352 160', x+' 0 '+w+' 160')
    const start = arms.indexOf('<g id="'+name+'"')
    write(name, header + arms.slice(start, arms.indexOf('</g>',start)+4) + '</svg>')
}