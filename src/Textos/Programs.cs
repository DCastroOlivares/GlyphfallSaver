using System;
using System.Collections.Generic;

// Text for the hacker's screen: invented programs that do nothing, written for this project.
// The first line of each one is its file name.
static class Programs
{
    public static readonly string[] All = Array.ConvertAll(Source.Replace("\r", "").Split('~'), p => p.Trim('\n'));

    // The same code for the other styles, without indentation or the lines with "#", which is a random digit there.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string program in All)
            {
                string[] code = program.Split('\n');
                for (int i = 1; i < code.Length; i++)
                    if (code[i].Trim() != "" && code[i].IndexOf('#') < 0) lines.Add(code[i].Trim());
            }
            return string.Join("\n", lines);
        }
    }

    const string Source = @"lantern.c
// lantern.c - follows a signal through the relay chain
#include ""relay.h""

static int knock(struct relay *r, uint32_t seed)
{
    uint8_t frame[64];
    int tries = 0;

    while (tries++ < MAX_TRIES) {
        fold_key(frame, seed ^ r->salt);
        if (relay_send(r, frame, sizeof frame) < 0)
            continue;
        if (relay_wait(r, 250) == RELAY_OPEN)
            return tries;
        seed = rotate(seed, 7) + 0x5bd1;
    }
    return -1;
}

int follow(struct chain *c, const char *goal)
{
    for (int hop = 0; hop < c->count; hop++) {
        struct relay *r = &c->relays[hop];
        int n = knock(r, c->seed);

        if (n < 0) {
            log_line(""hop %d is silent"", hop);
            return reroute(c, hop);
        }
        c->seed = mix(c->seed, r->reply);
        if (match(r->name, goal))
            return open_channel(r, c->seed);
    }
    return RELAY_LOST;
}
~
nightjar.py
# nightjar.py - listens on the quiet channels until something answers
import tide
from burrow import Tunnel, Echo

QUIET = 0.35
CHANNELS = range(11, 97, 2)

def drift(samples):
    base = sum(samples) / len(samples)
    return [round(s - base, 4) for s in samples]

class Nightjar:
    def __init__(self, tunnel, patience=40):
        self.tunnel = tunnel
        self.patience = patience
        self.heard = {}

    def listen(self, channel):
        with self.tunnel.tune(channel) as line:
            samples = line.read(512)
        if max(drift(samples)) < QUIET:
            return None
        return Echo.guess(samples, depth=6)

    def hunt(self):
        for turn in range(self.patience):
            for channel in CHANNELS:
                echo = self.listen(channel)
                if echo is None:
                    continue
                self.heard[channel] = echo
                if echo.repeats > 3:
                    return channel, echo.key()
            tide.wait(turn * 0.2)
        raise TimeoutError(""nobody is awake"")

if __name__ == ""__main__"":
    bird = Nightjar(Tunnel(""north-gate"", port=4417))
    channel, key = bird.hunt()
    print(f""channel {channel} sings {key}"")
~
burrow.go
// burrow.go - keeps a tunnel open while the ground moves
package burrow

import ""time""

type Tunnel struct {
    Hops  []Hop
    Depth int
    key   [32]byte
    done  chan bool
}

func (t *Tunnel) Dig(goal string) error {
    for t.Depth < len(t.Hops) {
        hop := t.Hops[t.Depth]
        if err := hop.Shake(t.key[:]); err != nil {
            t.key = Stir(t.key, byte(t.Depth))
            time.Sleep(40 * time.Millisecond)
            continue
        }
        if hop.Name == goal {
            go t.keepWarm()
            return nil
        }
        t.Depth++
    }
    return ErrBedrock
}

// A cold tunnel is a closed tunnel.
func (t *Tunnel) keepWarm() {
    beat := time.NewTicker(900 * time.Millisecond)
    for {
        select {
        case <-beat.C:
            t.Hops[t.Depth].Whisper(0x2e)
        case <-t.done:
            beat.Stop()
            return
        }
    }
}
~
tumbler.asm
;; tumbler.asm - turns the eight wheels of the lock
        section .data
wheels  db 0x4c, 0x1f, 0x93, 0x07, 0xe2, 0x58, 0xb6, 0x3d
turns   dq 0

        section .text
        global  tumble

tumble:
        push    rbx
        mov     rcx, 8
        lea     rsi, [wheels]
        xor     rax, rax

.next:
        movzx   rbx, byte [rsi]
        rol     rax, 5
        xor     rax, rbx
        add     byte [rsi], 0x11
        inc     rsi
        loop    .next

        cmp     ax, 0x0417
        je      .open
        inc     qword [turns]
        jmp     tumble

.open:
        ;; you can hear the click from here
        mov     rdi, rax
        call    raise_latch
        pop     rbx
        ret
~
foghorn.js
// foghorn.js - many small voices that sound like one big ship
import { harbour, buoy } from './coast.js';

const VOICES = 24;
const pause = ms => new Promise(done => setTimeout(done, ms));

function disguise(packet, voice) {
  const mask = (voice * 0x9e37) & 0xffff;
  return packet.map((b, i) => b ^ (mask >> (i % 8)));
}

async function sound(voice, packets) {
  const port = await harbour.moor({ name: `voice-${voice}`, quiet: true });
  let answered = 0;

  for (const packet of packets) {
    await port.send(disguise(packet, voice));
    if (await port.echo(120)) answered += 1;
    await pause(8 + (voice % 5));
  }
  return answered / packets.length;
}

export async function chorus(message) {
  const packets = buoy.slice(message, 48);
  const voices = Array.from({ length: VOICES }, (_, v) => sound(v, packets));
  const heard = await Promise.all(voices);
  const best = Math.max(...heard);

  if (best < 0.5) throw new Error('only fog out there');
  return heard.indexOf(best);
}
~
marmot.rs
// marmot.rs - stores what it finds and seals the door behind it
use std::collections::HashMap;

const BLOCK: usize = 4096;

pub struct Vault {
    blocks: Vec<[u8; BLOCK]>,
    index: HashMap<String, usize>,
    seal: u64,
}

impl Vault {
    pub fn unseal(&mut self, words: &str) -> Result<usize, Frost> {
        let mut key = words.bytes().fold(0x0417u64, |k, b| {
            k.rotate_left(9) ^ (b as u64).wrapping_mul(0x5bd1)
        });

        for (n, block) in self.blocks.iter_mut().enumerate() {
            for byte in block.iter_mut() {
                *byte ^= key as u8;
                key = key.rotate_right(3).wrapping_add(n as u64);
            }
        }
        if key != self.seal {
            return Err(Frost::WrongWords);
        }
        Ok(self.index.len())
    }

    /// Winter is long: take only what fits in the burrow.
    pub fn carry(&self, name: &str) -> Option<&[u8]> {
        let at = *self.index.get(name)?;
        self.blocks.get(at).map(|b| &b[..])
    }
}
";
}
