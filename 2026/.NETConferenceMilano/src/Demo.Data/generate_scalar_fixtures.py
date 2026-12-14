import json
import random
from datetime import datetime, timedelta, timezone
from pathlib import Path


OUTPUT = Path(__file__).parent / "Fixtures" / "catalog.json"
VERSION = 2

CATEGORIES = [
    {"id": 1, "name": "Tende e ripari", "prefix": "Tenda", "material": "nylon ripstop"},
    {"id": 2, "name": "Sacchi a pelo", "prefix": "Sacco a pelo", "material": "poliestere tecnico"},
    {"id": 3, "name": "Zaini", "prefix": "Zaino", "material": "nylon riciclato"},
    {"id": 4, "name": "Calzature", "prefix": "Scarpone", "material": "pelle scamosciata"},
    {"id": 5, "name": "Abbigliamento tecnico", "prefix": "Giacca", "material": "tessuto impermeabile"},
    {"id": 6, "name": "Cottura e idratazione", "prefix": "Kit outdoor", "material": "alluminio anodizzato"},
    {"id": 7, "name": "Illuminazione", "prefix": "Lampada", "material": "alluminio e policarbonato"},
    {"id": 8, "name": "Navigazione e sicurezza", "prefix": "Kit sicurezza", "material": "polimero rinforzato"},
    {"id": 9, "name": "Arrampicata", "prefix": "Attrezzatura climbing", "material": "lega leggera"},
    {"id": 10, "name": "Accessori da campeggio", "prefix": "Accessorio campeggio", "material": "acciaio inox"},
    {"id": 11, "name": "Attrezzatura trekking", "prefix": "Attrezzo trekking", "material": "alluminio"},
    {"id": 12, "name": "Guide digitali", "prefix": "Guida", "material": "contenuto digitale"},
]

CURATED = [
    (1, "Tenda Aliseo 2P", "Tenda da trekking ultraleggera per due persone, stabile con vento e rapida da montare dopo una giornata sul sentiero.", "Nordvia", 42900),
    (1, "Tenda Bivacco Alta Quota", "Riparo compatto quattro stagioni con falda estesa e struttura resistente per bivacchi esposti in montagna.", "Alpina", 58900),
    (1, "Tenda Bosco 3P", "Tenda spaziosa per tre escursionisti, con doppio ingresso e abside asciutta per gli zaini durante la pioggia.", "Sentiero Vivo", 51900),
    (1, "Tarp Vela", "Telo tarp versatile e leggero da usare come riparo minimalista durante trekking estivi e campeggio itinerante.", "Nordvia", 15900),
    (2, "Sacco a pelo Boreale -8", "Sacco a pelo invernale con imbottitura sintetica, comfort sottozero e cappuccio regolabile per notti fredde in quota.", "Alpina", 27900),
    (2, "Sacco a pelo Brezza 5", "Sacco a pelo tre stagioni con ingombro ridotto, adatto a trekking primaverili e rifugi non riscaldati.", "Sentiero Vivo", 18900),
    (2, "Sacco a pelo Piuma 0", "Modello leggero con imbottitura in piuma certificata, pensato per ridurre peso e volume nello zaino.", "Nordvia", 34900),
    (2, "Lenzuolo termico Trek", "Liner traspirante che aggiunge calore al sacco a pelo e protegge il rivestimento durante i viaggi.", "Passo Lungo", 4900),
    (3, "Zaino Traversata 38", "Zaino da trekking da 38 litri con schienale ventilato, cintura stabile e accesso rapido alla borraccia.", "Passo Lungo", 19900),
    (3, "Zaino Alta Via 55", "Zaino da escursione multi-giorno con telaio regolabile, coprizaino integrato e carico bilanciato.", "Alpina", 26900),
    (3, "Zaino Giornaliero 22", "Zaino compatto per gite giornaliere con tasca per sacca idrica e copertura antipioggia rimovibile.", "Sentiero Vivo", 8900),
    (3, "Zaino Portabimbo Sentiero", "Zaino portabimbo con seduta regolabile, supporto stabile e capiente tasca per gli oggetti essenziali.", "Nordvia", 32900),
    (4, "Scarpone Roccia Mid GTX", "Scarpone impermeabile da trekking con suola aderente su pietra bagnata e supporto per traversate con zaino.", "Pietra Alta", 21900),
    (4, "Scarpa Leggera Dolomia", "Scarpa bassa e traspirante per sentieri asciutti, con grip affidabile e tomaia resistente all'abrasione.", "Pietra Alta", 14900),
    (4, "Scarpone Invernale Ghiaccio", "Calzatura isolata per neve e freddo, compatibile con ramponcini e adatta a itinerari invernali.", "Alpina", 25900),
    (4, "Sandalo Guado", "Sandalo da viaggio con suola robusta e asciugatura rapida per attraversamenti e campeggi estivi.", "Passo Lungo", 7900),
    (5, "Giacca Pioggia Frontale", "Guscio impermeabile e traspirante con cappuccio regolabile, pensato per escursioni prolungate sotto la pioggia.", "Nordvia", 18900),
    (5, "Piumino Sosta Calda", "Strato isolante leggero da indossare durante le pause in quota e comprimere nello zaino.", "Alpina", 22900),
    (5, "Pantalone Trekking Flessibile", "Pantalone elasticizzato ad asciugatura rapida con ginocchia rinforzate per percorsi lunghi e rocciosi.", "Sentiero Vivo", 11900),
    (5, "Maglia Merino Strato Base", "Maglia termica in lana merino che gestisce l'umidità e limita gli odori durante più giorni di cammino.", "Passo Lungo", 8900),
    (6, "Filtro Acqua Sorgente", "Filtro compatto per rendere potabile l'acqua di torrenti e sorgenti durante trekking lontani dai rifornimenti.", "Acqua Chiara", 6900),
    (6, "Fornello Vento Calmo", "Fornello da campeggio stabile e compatto con regolazione fine della fiamma anche con brezza moderata.", "Campo Aperto", 5900),
    (6, "Borraccia Termica 750", "Borraccia in acciaio isolata per mantenere l'acqua fresca durante le escursioni estive.", "Acqua Chiara", 3900),
    (6, "Pentola Leggera Duo", "Set da cottura annidabile per due persone, con manici pieghevoli e coperchio utilizzabile come piatto.", "Campo Aperto", 4900),
    (7, "Lanterna Campo Diffusa", "Lanterna ricaricabile con luce diffusa e modalità bassa per illuminare la tenda senza abbagliare.", "Lumen Selvaggio", 6900),
    (7, "Frontale Alba 500", "Lampada frontale da 500 lumen con fascio regolabile, blocco tasti e autonomia per partenze prima dell'alba.", "Lumen Selvaggio", 5900),
    (7, "Luce Segnapasso Rossa", "Luce rossa a basso consumo per consultare la mappa e muoversi al campo preservando la visione notturna.", "Campo Aperto", 2900),
    (8, "Bussola Carta Nord", "Bussola da orientamento con base trasparente, scala millimetrata e ghiera leggibile con i guanti.", "Orizzonte", 2900),
    (8, "Kit Primo Soccorso Via", "Kit compatto di primo soccorso con medicazioni essenziali per escursioni e trekking di più giorni.", "Orizzonte", 3900),
    (8, "Beacon Emergenza Alpine", "Beacon personale con segnalazione luminosa e acustica per emergenze in aree remote.", "Alpina", 11900),
    (9, "Imbrago Falesia Regolabile", "Imbrago regolabile con quattro porta-materiali per arrampicata sportiva e vie multipitch.", "Verticale", 7900),
    (9, "Casco Roccia Ventilato", "Casco leggero con regolazione rapida e ampia ventilazione per arrampicata e alpinismo estivo.", "Verticale", 6900),
    (9, "Set Rinvii Granito", "Set di rinvii robusti con moschettoni ergonomici per falesia e vie di montagna.", "Pietra Alta", 10900),
    (10, "Materassino Notte Serena", "Materassino isolante con valvola rapida per dormire comodi su terreno irregolare in campeggio.", "Campo Aperto", 9900),
    (10, "Amaca Bosco Alto", "Amaca leggera con cinghie larghe per soste e campeggio rispettoso degli alberi.", "Sentiero Vivo", 5900),
    (10, "Tavolo Pieghevole Campo", "Tavolo da campeggio pieghevole con piano stabile e struttura facile da trasportare in auto.", "Campo Aperto", 8900),
    (11, "Bastoncini Salita Fluida", "Bastoncini telescopici in alluminio con lacci regolabili per alleggerire le ginocchia in discesa.", "Passo Lungo", 6900),
    (11, "Ghette Neve Alta", "Ghette impermeabili con chiusura frontale e cinturino sostituibile per neve e fango.", "Alpina", 4900),
    (12, "Guida digitale Dolomiti in tre giorni", "Itinerario digitale con tappe, dislivelli, punti acqua e alternative meteo per un trekking di tre giorni nelle Dolomiti.", "Orizzonte", 1290),
    (12, "Guida digitale Campeggio leggero", "Manuale digitale pratico per pianificare un campeggio leggero, scegliere il riparo e gestire acqua e cottura.", "Sentiero Vivo", 990),
]

CATEGORY_TOTALS = [12, 11, 11, 10, 10, 9, 9, 8, 8, 9, 9, 4]
BRANDS = [
    "Nordvia",
    "Alpina",
    "Sentiero Vivo",
    "Passo Lungo",
    "Pietra Alta",
    "Campo Aperto",
    "Acqua Chiara",
    "Orizzonte",
    "Verticale",
    "Lumen Selvaggio",
]
FEATURES = [
    "leggero per escursioni di più giorni",
    "resistente per sentieri rocciosi",
    "compatto per campeggio itinerante",
    "confortevole nelle uscite sotto la pioggia",
    "adatto a trekking in alta quota",
    "pratico per bivacchi e rifugi",
    "pensato per percorsi boschivi",
    "facile da regolare anche con i guanti",
    "con materiali ad asciugatura rapida",
    "stabile su terreno irregolare",
]
USES = [
    "cammini alpini e traversate",
    "weekend in tenda con meteo variabile",
    "escursioni giornaliere con zaino leggero",
    "notte all'aperto lontano dai rifugi",
    "percorsi umidi tra boschi e torrenti",
    "viaggi in campeggio e soste in quota",
    "salite prima dell'alba e rientri serali",
    "itinerari con dislivello e fondo misto",
]
MATERIALS = [
    "nylon ripstop",
    "poliestere tecnico",
    "alluminio anodizzato",
    "tessuto impermeabile",
    "acciaio inox",
    "materiale riciclato",
]


def make_product(
    code,
    category_id,
    name,
    description,
    brand,
    price_cents,
    is_curated,
    index,
    material,
):
    is_digital = category_id == 12
    if is_digital:
        return {
            "code": code,
            "categoryId": category_id,
            "type": "digital",
            "name": name,
            "description": description,
            "priceCents": price_cents,
            "brand": brand,
            "weightGrams": None,
            "specifications": {
                "material": "contenuto digitale",
                "dimensions": {
                    "lengthCentimeters": 0.0,
                    "widthCentimeters": 0.0,
                    "heightCentimeters": 0.0,
                },
                "careInstructions": None,
            },
            "isCurated": is_curated,
            "inventoryQuantity": None,
            "downloadFormat": "PDF" if index % 2 == 0 else "EPUB",
            "fileSizeBytes": 650_000 + (index * 7_919 % 1_500_000),
        }

    return {
        "code": code,
        "categoryId": category_id,
        "type": "physical",
        "name": name,
        "description": description,
        "priceCents": price_cents,
        "brand": brand,
        "weightGrams": 180 + (index * 73 % 4_800),
        "specifications": {
            "material": material,
            "dimensions": {
                "lengthCentimeters": round(8 + index * 0.37 % 95, 1),
                "widthCentimeters": round(6 + index * 0.19 % 65, 1),
                "heightCentimeters": round(2 + index * 0.11 % 48, 1),
            },
            "careInstructions": (
                "Asciugare all'aria e non riporre bagnato."
                if index % 4 == 0
                else None
            ),
        },
        "isCurated": is_curated,
        "inventoryQuantity": index * 17 % 121,
        "downloadFormat": None,
        "fileSizeBytes": None,
    }


def make_catalog():
    products = []
    curated_category_counts = [0] * len(CATEGORIES)
    for index, item in enumerate(CURATED, start=1):
        category_id, name, description, brand, price_cents = item
        category = CATEGORIES[category_id - 1]
        curated_category_counts[category_id - 1] += 1
        products.append(
            make_product(
                f"OUT-{index:04d}",
                category_id,
                name,
                description,
                brand,
                price_cents,
                True,
                index,
                category["material"],
            )
        )

    category_slots = []
    for category, total, curated_count in zip(
        CATEGORIES, CATEGORY_TOTALS, curated_category_counts
    ):
        category_slots.extend([category["id"]] * (total - curated_count))
    random.Random(20261115).shuffle(category_slots)

    for index, category_id in enumerate(category_slots, start=len(CURATED) + 1):
        category = CATEGORIES[category_id - 1]
        feature = FEATURES[index * 7 % len(FEATURES)]
        use = USES[index * 11 % len(USES)]
        material = MATERIALS[index * 13 % len(MATERIALS)]
        name = f"{category['prefix']} {feature} {index:04d}"
        description = (
            f"{category['prefix']} {feature}, indicato per {use}. "
            f"La costruzione in {material} offre una soluzione affidabile "
            "per organizzare l'attrezzatura e affrontare condizioni variabili."
        )
        price_cents = 1_900 + (index * 7_919 % 48_000)
        products.append(
            make_product(
                f"OUT-{index:04d}",
                category_id,
                name,
                description,
                BRANDS[index * 5 % len(BRANDS)],
                price_cents,
                False,
                index,
                material,
            )
        )

    review_counts = [0] * len(products)
    for index in range(40):
        if index < 4:
            review_counts[index] = 0
        elif index < 12:
            review_counts[index] = 1
        elif index < 20:
            review_counts[index] = 7
        else:
            review_counts[index] = 4

    filler_review_counts = [5] * 10 + [3] * 20 + [2] * 18 + [1] * 10 + [0] * 12
    for index, count in enumerate(filler_review_counts, start=40):
        review_counts[index] = count

    reviews = []
    review_titles = [
        "Molto pratico sul sentiero",
        "Buona scelta per il campeggio",
        "Leggero e facile da usare",
        "Ha superato la prova della pioggia",
        "Confortevole anche dopo molte ore",
        "Qualità adeguata al prezzo",
    ]
    review_bodies = [
        "L'ho usato durante una traversata e si è dimostrato affidabile. Occupa poco spazio nello zaino.",
        "Montaggio semplice e materiali convincenti. È stato utile anche con un cambio improvviso del meteo.",
        "Comodo da trasportare e pratico nelle soste. La descrizione corrisponde bene all'uso reale.",
        "Dopo diverse uscite mantiene una buona stabilità e non ha mostrato problemi sul terreno irregolare.",
        "Per un'escursione di più giorni offre un buon equilibrio tra peso, comfort e facilità di manutenzione.",
        "La resa è discreta; per condizioni molto fredde o impegnative sceglierei un modello più specifico.",
    ]
    base_date = datetime(2024, 1, 1, tzinfo=timezone.utc)
    sequence = 0
    for product_index, (product, count) in enumerate(zip(products, review_counts)):
        for review_index in range(count):
            sequence += 1
            rating = (sequence * 7 + product_index + review_index) % 5 + 1
            created_at = base_date + timedelta(days=(sequence * 37) % 700, minutes=sequence % 1_440)
            reviews.append(
                {
                    "sequence": sequence,
                    "productCode": product["code"],
                    "rating": rating,
                    "title": review_titles[sequence * 3 % len(review_titles)],
                    "body": review_bodies[(sequence + rating) % len(review_bodies)],
                    "createdAtUtc": created_at.isoformat(timespec="seconds").replace(
                        "+00:00", "Z"
                    ),
                }
            )

    queries = [
        {
            "id": "trekking-leggero",
            "text": "tenda da trekking leggera e stabile per due persone",
            "expectedProductCodes": ["OUT-0001", "OUT-0004", "OUT-0003"],
        },
        {
            "id": "notte-fredda",
            "text": "sacco a pelo caldo per dormire in montagna sottozero",
            "expectedProductCodes": ["OUT-0005", "OUT-0007", "OUT-0006"],
        },
        {
            "id": "pioggia",
            "text": "giacca impermeabile per escursioni sotto la pioggia",
            "expectedProductCodes": ["OUT-0017", "OUT-0003", "OUT-0009"],
        },
        {
            "id": "acqua-sicura",
            "text": "filtrare acqua di torrente durante un trekking",
            "expectedProductCodes": ["OUT-0021", "OUT-0023", "OUT-0010"],
        },
        {
            "id": "orientamento-notturno",
            "text": "luce rossa e bussola per orientarsi di notte",
            "expectedProductCodes": ["OUT-0027", "OUT-0028", "OUT-0026"],
        },
        {
            "id": "campeggio-leggero",
            "text": "guida digitale per campeggio leggero e attrezzatura essenziale",
            "expectedProductCodes": ["OUT-0040", "OUT-0039", "OUT-0034"],
        },
    ]

    return {
        "version": VERSION,
        "categories": [{"id": item["id"], "name": item["name"]} for item in CATEGORIES],
        "products": products,
        "reviews": reviews,
        "queries": queries,
    }


def main():
    catalog = make_catalog()
    if len(catalog["products"]) != 110 or len(catalog["reviews"]) != 300:
        raise ValueError(
            f"Unexpected fixture counts: {len(catalog['products'])} products, "
            f"{len(catalog['reviews'])} reviews."
        )
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(
        json.dumps(catalog, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(
        f"Wrote {len(catalog['products'])} products, {len(catalog['reviews'])} reviews, "
        f"and {len(catalog['queries'])} prepared queries to {OUTPUT}."
    )


if __name__ == "__main__":
    main()
