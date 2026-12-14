import png

## Avem nevoie de 3 PNG-uri pentru textură, și nu prea contează exact cum va arăta
# deci le facem gri, având grijă să nu îl facem prea rough, metalic, sau cu emisivitate

# Prima imagine este Diffuse
png.from_array([[110,110,110]*4 for _ in range(4)], 'RGB').save("GPHS-RTG_TextureAtlas_Diffuse.png")

# A doua imagine este Normal
png.from_array([[128,128,255]*4 for _ in range(4)], 'RGB').save("GPHS-RTG_TextureAtlas_Normal.png")

# A treia imagine este PBR
png.from_array([[240,128,0]*4 for _ in range(4)], 'RGB').save("GPHS-RTG_TextureAtlas_PBR.png")

# O a patra imagine opțională ar fi Emissive pentru chestii care lucesc
# Nicio idee cum fun©tionează, deci nu o facem deocamdată
# png.from_array([[0,0,0]*4 for _ in range(4)], 'RGB
').save("GPHS-RTG_TextureAtlas_Emissive.png")
