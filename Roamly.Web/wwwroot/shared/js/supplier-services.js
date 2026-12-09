(function () {
  "use strict";
  const categories = [
    { id:"restaurants", name:"Restaurants & cafés", icon:"fa-utensils" },
    { id:"cooking", name:"Cooking Classes & Tastings", icon:"fa-utensils" },
    { id:"farms", name:"Tourism farms", icon:"fa-seedling" },
    { id:"guides", name:"Licensed tour guides", icon:"fa-landmark" },
    { id:"crafts", name:"Crafts & heritage workshops", icon:"fa-palette" },
    { id:"hiking", name:"Hiking & Trail Companies", icon:"fa-person-hiking", examples:"Local guides, mountain hiking routes, cave exploration" },
    { id:"equipment", name:"Outdoor Equipment Rentals", icon:"fa-person-biking", examples:"Camping kits, bicycles, climbing gear, kayaks" },
    { id:"sports", name:"Water & Adventure Sports", icon:"fa-water", examples:"Rafting, zip-line, kayaking, training sessions" },
    { id:"reserves", name:"Nature Reserves & Campsites", icon:"fa-tree", examples:"Park tickets, safari tours, campsites and cabins" },
    { id:"transport", name:"Specialized Transport", icon:"fa-truck-pickup", examples:"4x4 desert trips, remote-area transport, speedboats" }
  ];
  const serviceTypes = {
    hiking:["Local tourist guides","Organizing mountain hiking routes","Cave and valley exploration tours"],
    equipment:["Camping equipment rental","Mountain bike rental","Climbing gear rental","Kayak rental"],
    sports:["Rafting trips","Zip-line sessions","Kayaking tours","Outdoor training"],
    reserves:["Nature reserve entry","Safari tours","Campsite booking","Cabin stays"],
    transport:["4x4 desert trips","Remote area transfers","Speedboat rental"]
  };
  function normalizeType(type) {
    if (type === "Mountain hiking routes") return "Organizing mountain hiking routes";
    if (type === "Cave exploration tours") return "Cave and valley exploration tours";
    return type;
  }
  const categoryPhotos = {
    hiking: "https://images.unsplash.com/photo-1551632811-561732d1e306?auto=format&fit=crop&w=1200&q=85",
    equipment: "https://images.unsplash.com/photo-1478131143081-80f7f84ca84d?auto=format&fit=crop&w=1200&q=85",
    sports: "https://images.unsplash.com/photo-1500375592092-40eb2168fd21?auto=format&fit=crop&w=1200&q=85",
    reserves: "https://images.unsplash.com/photo-1472396961693-142e6e269027?auto=format&fit=crop&w=1200&q=85",
    transport: "https://images.unsplash.com/photo-1464822759023-fed622ff2c3b?auto=format&fit=crop&w=1200&q=85"
  };
  window.RoamlySupplierServices = { categories, serviceTypes, normalizeType, categoryPhotos };
})();
