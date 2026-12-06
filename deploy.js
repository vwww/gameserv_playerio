import { readFile, glob } from 'node:fs/promises'
import { parse } from 'node:path'

const Cookie = await readFile('deploy.cookie.txt', 'utf8')

async function getKey () {
    const resp = await fetch('https://playerio.com/my/account/details', { headers: { Cookie } })
    const respText = await resp.text()

    return respText.match(/href="\/my\/account\/delete\/([a-z0-9]+)"/)?.[1]
}

async function tryDeployGame (game, body, key) {
    const resp = await fetch(`https://playerio.com/my/multiplayer/gamecodeupload/${game}/${key}`, {
        method: 'POST',
        headers: { Cookie },
        body: body,
    })
    return resp.status == 200 && await resp.text() == `go:/my/multiplayer/gamecode/${game}/${key}`
}

async function upload (file, game, base, key) {
    const body = new FormData()
    body.append('Dll', new File([await readFile(file)], base, { type: 'application/x-msdownload' }))
    body.append('DllFilename', `C:\\fakepath\\${base}`)
    // body.append('Pdb', new File([], '', { type: 'application/octet-stream' }))
    // body.append('PdbFilename', '')
    body.append('Notes', 'Continuous integration deployment')
    body.append('Enabled', 'on')

    const ok = await tryDeployGame(game, body, key)

    console.log(`${game}: upload ${ok ? 'success' : 'failed'}`)
}

async function tryClean (game, key) {
    const resp = await fetch(`https://playerio.com/my/multiplayer/gamecode/${game}/${key}`, { headers: { Cookie } })
    if (resp.status != 200) return false
    const respText = await resp.text()

    for (const match of respText.matchAll(new RegExp(`href="/my/multiplayer/changecodeenabled/${RegExp.escape(game)}/(\\d+)/[01]/${RegExp.escape(key)}\\?page=\\d+"`, 'g'))) {
        const id = match[1]
        const resp = await fetch(`https://playerio.com/my/multiplayer/deletecode/${game}/${id}/${key}`, {
            method: 'POST',
            headers: { Cookie },
        })
        console.log(`${game}: delete ${id} ${resp.status == 200 ? 'success' : 'failed'}`)
    }

    return true
}

async function clean (game, key) {
    const ok = await tryClean(game, key)

    console.log(`${game}: clean ${ok ? 'success' : 'failed'}`)
}

let filter = process.argv[2]
if (!filter) {
    console.error('missing filter')
} else if (filter == 'all') {
    filter = '*'
}

// Test session
const key = await getKey()
if (!key) {
    console.error('session cookie not valid')
    process.exit(1)
}

// Deploy games
async function processFile (file) {
    const { name: game, base } = parse(file)

    await clean(game, key)
    await upload(file, game, base, key)
}

const tasks = []
for await (const file of glob(`_dist/${filter}.dll`)) {
    tasks.push(processFile(file))
}
await Promise.allSettled(tasks)
