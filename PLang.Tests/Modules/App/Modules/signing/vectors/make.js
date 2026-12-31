// What another language writes: the plan's table, with nothing of plang's code. Made-up keys.
const crypto = require('crypto');

const pkcs8 = Buffer.from('302e020100300506032b657004220420', 'hex');
const key = seed => {
  const secret = crypto.createPrivateKey({ key: Buffer.concat([pkcs8, Buffer.alloc(32, seed)]), format: 'der', type: 'pkcs8' });
  const identity = crypto.createPublicKey(secret).export({ format: 'der', type: 'spki' }).subarray(-32).toString('base64url');
  return { secret, identity };
};
const bound = (...fields) => Buffer.concat(fields.flatMap(field => {
  const bytes = Buffer.from(field);
  const length = Buffer.alloc(4);
  length.writeInt32BE(bytes.length);
  return [length, bytes];
}));
const sha256 = bytes => crypto.createHash('sha256').update(bytes).digest('base64');
const signing = l => bound('plang signature 1', l.type, l.nonce, l.created, l.expires ?? '', l.identity,
  l.hash.type, l.hash.value, ...(l.contract ?? []));

// a layer over `value`, the text of a record or of a layer
function sign(who, nonce, value, hashed, contract) {
  const layer = { '@schema': 'signature', type: 'ed25519', nonce, created: '2026-12-31T10:00:00.000Z',
    expires: '2126-12-31T10:00:00.000Z', identity: who.identity, ...(contract && { contract }),
    hash: { type: 'sha256', value: sha256(hashed) } };
  const signature = crypto.sign(null, signing(layer), who.secret);
  const written = JSON.stringify({ ...layer, signature: signature.toString('base64') });
  return { text: written.slice(0, -1) + ',"value":' + value + '}', layer, signature };
}

const characters = "þæö 😀 + < > & ' \" \\ \n";
const record = JSON.stringify({ '@schema': 'data', type: { name: 'text' }, value: characters });
const contract = ["plang request GET http://a.is/?q=1+2&to='b' <þ😀> ` \" \\ \n \u001f \u007f", 'second'];

const plain = sign(key(1), '11111111-1111-4111-8111-111111111111', record, record);
const contracted = sign(key(1), '22222222-2222-4222-8222-222222222222', record, record, contract);
const under = sign(key(1), '33333333-3333-4333-8333-333333333333', record, record, contract);
const over = sign(key(2), '44444444-4444-4444-8444-444444444444', under.text,
  bound('plang signature over signature 1', signing(under.layer), under.signature));

// a named identity deep in a dict, for NameFromOutsideTests
const named = '{"@schema":"data","type":{"name":"dict"},"value":{"a":{"type":{"name":"dict"},"value":{"b":{"type":{"name":"list"},"value":[{"type":{"name":"dict"},"value":{"who":{"type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"eqwJonSw_n7EDvl9gTDBH02eLNsbfPAHoaQINW4T2cM"}}}}]}}}}}';
const deep = sign(key(1), '55555555-5555-4555-8555-555555555555', named, named);

const identity = '{"@schema":"data","type":{"name":"identity"},"value":{"name":"Ingi","publicKey":"4mvELKfZnH-1dWw6GgH7_PBn6rN9-FVqAKlPQjfKsbc"}}';
const top = sign(key(1), '66666666-6666-4666-8666-666666666666', identity, identity);

// signed-over-json.plang beside these was signed by plang before the table, and is not made here
for (const [name, made] of Object.entries({ plain, contracted, over, 'named-deep': deep, named: top }))
  require('fs').writeFileSync(require('path').join(__dirname, name + '.plang'), made.text);
console.log('one', key(1).identity, 'two', key(2).identity);
