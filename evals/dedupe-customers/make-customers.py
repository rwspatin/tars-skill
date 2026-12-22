"""Writes customers.csv-style rows to stdout: python3 make-customers.py 60000 > customers.csv"""
import random
import sys

FIRST = "José João Maria Ana Paulo Pedro Lucas Mariana Fernanda Ricardo Beatriz Antônio Cláudia Márcia Sérgio Renata Tiago Débora Vinícius Letícia Gustavo Camila Rafael Patrícia Eduardo".split()
LAST = "Silva Santos Oliveira Souza Rodrigues Ferreira Alves Pereira Lima Gomes Costa Ribeiro Martins Carvalho Almeida Lopes Soares Fernandes Vieira Barbosa Rocha Dias Nascimento Andrade Moreira Nunes Marques Machado Mendes Freitas Cardoso Ramos Gonçalves Santana Teixeira Araújo Pinto Cavalcanti Monteiro Moura".split()


def typo(name):
    chars = list(name)
    for _ in range(random.choice([1, 1, 2])):
        at, kind = random.randrange(len(chars)), random.random()
        if kind < .4:
            chars[at] = random.choice("abcdeimnorstu")
        elif kind < .7 and len(chars) > 4:
            chars.pop(at)
        else:
            chars.insert(at, random.choice("aeioslr"))
    name = "".join(chars)
    if random.random() < .3:
        name = name.upper()
    return name.replace(" ", "  ", 1) if random.random() < .2 else name


random.seed(7)
names = []
print("id,name")
for i in range(1, int(sys.argv[1]) + 1):
    names.append(typo(random.choice(names)) if names and random.random() < .06
                 else " ".join([random.choice(FIRST), *(random.choice(LAST) for _ in range(3))]))
    print(f"{i},{names[-1]}")
