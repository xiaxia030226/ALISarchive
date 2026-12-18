// Requires Node.js, @resvg/resvg-js@2.6.2 and pngjs@7.
// Each top-level SVG group carries absolute joint x, y and sorting order.
const {Resvg} = require('@resvg/resvg-js')
const {PNG} = require('pngjs')
const fs = require('fs')
const path = require('path')
const svg = fs.readFileSync(path.join(__dirname, 'Aris.svg'), 'utf8')
const output = path.join(__dirname, '../../Assets/Art/Aris')
const preview = path.join(__dirname, '../../Temp')
const header = svg.substring(0, svg.indexOf('</defs>') + 7)
const layers = [...svg.matchAll(/^ <g id="(\w+)" data-pivot="(\d+) (\d+) (\d+)"[\s\S]*?^ <\/g>/gm)]
const parts = []
const render = source => new Resvg(source).render().asPng()

fs.mkdirSync(path.join(output, 'Parts'), { recursive: true })
fs.mkdirSync(preview, { recursive: true })
for (const [layer, name, left, top, z] of layers) {
    const src = PNG.sync.read(render(header + layer + '</svg>'))
    let x0 = src.width, y0 = src.height, x1 = 0, y1 = 0
    for (let y = 0; y < src.height; y++) {
        for (let x = 0; x < src.width; x++) {
            if (src.data[(src.width * y + x) * 4 + 3]) {
                x0 = Math.min(x0, x)
                y0 = Math.min(y0, y)
                x1 = Math.max(x1, x + 1)
                y1 = Math.max(y1, y + 1)
            }
        }
    }
    if (x1 <= x0 || y1 <= y0) throw new Error('Empty layer ' + name)
    const width = x1 - x0, height = y1 - y0
    const cropped = new PNG({width:width + 8, height:height + 8})
    PNG.bitblt(src, cropped, x0, y0, width, height, 4, 4)
    fs.writeFileSync(path.join(output, 'Parts', name + '.png'), PNG.sync.write(cropped))
    parts.push({name, x:+left, y:+top, px:left - x0 + 4, py:top - y0 + 4, order:+z})
}
fs.writeFileSync(path.join(output, 'Rig.json'), JSON.stringify({parts}, null, 2) + '\n')
fs.writeFileSync(path.join(preview, 'Aris.png'), render(svg))

