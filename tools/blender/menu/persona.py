import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
def persona(x=0,y=0,giro=0, mujer=False, pelo="gente.pelo_corto", extras=()):
    hc=1.5+0.92*0.124
    partes=[]
    r,n=poner("gente.cuerpo_mujer" if mujer else "gente.cuerpo_hombre",x,y,0,giro); partes+=n
    for pid in ("gente.cabeza","gente.ojos","gente.cejas_finas" if mujer else "gente.cejas_gruesas",pelo)+tuple(extras):
        r2,n2=poner(pid,x,y,hc,giro); partes+=n2
    return partes
if __name__=="__main__":
    c.escena_vacia(); cielo(); sol(); piso()
    p=persona()
    names=set()
    for o in p:
        for s in o.material_slots: names.add(s.material.name if s.material else None)
    print("MATS",names)
    camara((0.6,3.2,1.5),(0,0,1.2),lente=50,ancho=400,alto=500,muestras=16)
    foto("/tmp/menu_video/persona.png")
