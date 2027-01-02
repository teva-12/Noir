// The quiz personalities. Shared by the "Find Your RΛZZMN" section and by customer accounts.
const personas=[
 {key:'rebel',design:15,title:'The Rebel',copy:'A scarlet flash and a cat with attitude. Nine Lives puts a little mischief in your pocket.'},
 {key:'minimalist',design:9,title:'The Minimalist',copy:'You notice the finer details. Black Slate keeps the palette quiet and lets the texture do the talking.'},
 {key:'romantic',design:5,title:'The Romantic',copy:'You have a soft spot for pieces with a story. Moon Maiden brings a golden crescent and Art Nouveau lines to your everyday carry.'},
 {key:'night-owl',design:16,title:'The Night Owl',copy:'The city feels like yours after midnight. After Hours pairs an inky silhouette with a glow of vermilion.'}
]
const personaQuestions=[
 ['Your perfect evening?',['A last-minute gig','A book and a coffee','Dinner by candlelight','A midnight drive'],[0,1,2,3]],
 ['What feels most like you?',['Vintage silk and gold','A biker jacket and boots','Dark denim and silver','Clean lines, no logos'],[2,0,3,1]],
 ['Pick your palette.',['Graphite & silver','Scarlet & black','Midnight & ember','Sage & gold'],[1,0,3,2]]
]
const personaColours=[['#cf3431','#181516'],['#403f43','#d8d6d1'],['#96a17c','#edbc65'],['#171c30','#ec623a']]
const personaPaths=['M14 2 4 14h7l-1 8 10-13h-7z','M12 2 22 12 12 22 2 12z M12 7l5 5-5 5-5-5z','M12 21C8 18 2 14 2 8a5 5 0 0 1 10 0 5 5 0 0 1 10 0c0 6-6 10-10 13Z','M19 16A9 9 0 0 1 9 3a9.5 9.5 0 1 0 10 13ZM17 3v7m-3.5-3.5h7']
// Two answers agreeing decide the personality; otherwise the middle answer does.
const personaFor=a=>personas[a[0]===a[2]?a[0]:a[1]]
const personaByKey=key=>personas.find(p=>p.key===key)
// The wallet that stands for a personality; falls back to any wallet in stock if that design is hidden or sold out.
function personaPiece(p){
 let id=p.design
 if(!byId(id)||!inStock(id))id=groups.wallets.find(x=>byId(x)&&inStock(x))||id
 return id
}
