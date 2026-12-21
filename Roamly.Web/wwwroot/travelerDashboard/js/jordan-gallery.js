(() => {
  const images = {
    "amman": ["https://www.jordanprivatetours.net/images/Amman_Citadel.jpg","https://images.memphistours.com/large/504571608_Amman_Citadel_1.jpg"],
    "salt": ["https://i0.wp.com/tayaramuse.com/wp-content/uploads/2018/08/DSC6892-1-scaled.jpg?resize=1100%2C734&ssl=1","https://universes.art/fileadmin/user_upload/Art-Destinations/Jordan/As-Salt/Abu_Jaber_House/00-21-Abu-Jaber-House-IMG_3085-B.jpg"],
    "jerash": ["https://www.zigzagging.net/wp-content/uploads/2014/03/Jerash-27.jpg","https://www.solitarywanderer.com/wp-content/uploads/2015/12/oval-plaza-roman-ruins-in-jerash-1024x686.jpg"],
    "ajloun": ["https://jordanaddress.com/storage/destinations/17648347671696570959.webp","https://bestdestinationtours.com/storage/14071/conversions/Ajloun-webp.webp"],
    "irbid": ["https://www.egypttoursplus.com/wp-content/uploads/2025/07/View-of-the-Clock-Tower-in-the-center-of-Irbid-Jordan.webp","https://farm4.staticflickr.com/3938/15565557615_20ecf932b7_b.jpg"],
    "umm-qais": ["https://www.ancienttravel.org/images/responsive/sites/gadara-theater-umm-qais-luna-800.webp","https://universes.art/fileadmin/_processed_/8/d/csm_01-1-IMG_4295-A_806b53e350.jpg"],
    "madaba": ["https://images.squarespace-cdn.com/content/v1/57b9b98a29687f1ef5c622df/1477598252611-D9IFP4LAZRGP1OZGULRB/Mosaic-map+in+madaba","https://nebotours.com/wp-content/uploads/2021/12/sites-madaba.jpg"],
    "dead-sea": ["https://images.locationscout.net/2023/04/dead-sea-shore-jordan-ppea.jpg?h=1100&q=83","https://i0.wp.com/www.touristjordan.com/wp-content/uploads/2023/02/dead-sea-jordan-sunrise.jpg?resize=2048%2C1365&ssl=1"],
    "karak": ["https://jordantours.net/wp-content/uploads/2023/06/karak-1024x683.jpg","https://www.zamantours.com/wp-content/uploads/2020/05/kerak-Castle-1.jpg"],
    "dana": ["https://images.pexels.com/photos/29328918/pexels-photo-29328918/free-photo-of-stunning-dana-biosphere-reserve-landscape-in-jordan.jpeg?auto=compress&w=1260&h=750&dpr=1","https://jordan-car-and-driver.com/wp-content/uploads/2019/07/The_Dana_Biosphere_Reserv-Dana_Biosphere_Reserve-20000000016097360-1024x768.jpg"],
    "petra": ["https://magazine.travel/wp-content/uploads/2021/05/Weltwunder-Al-Khazneh-Schatzhaus-Petra-UNESCO-Weltkulturerbe-Jordanien-768x1024.jpeg","https://www.omallqura.com/wp-content/uploads/2018/06/al-khazneh2-e1558010957734.jpg"],
    "wadi-rum": ["https://www.hdwallpapers.org/uploads/cache/974010593/Wadi_Rum_Desert_Sandstone_Jordan-600x338-MM-90.jpg","https://www.muchbetteradventures.com/magazine/content/images/2022/09/martian-domes-jordan-2.jpg"],
    "aqaba": ["https://www.muchbetteradventures.com/magazine/content/images/2023/11/Aqaba_Red_Sea_Jordan_Canva-2.jpeg","https://images.squarespace-cdn.com/content/v1/5f7f580e2a273179f84ceaee/232b7461-7b6b-4bd1-9b26-ad7d75db7d5d/aqaba-city.jpg"],
    "pella": ["https://www.biblicalarchaeology.org/wp-content/uploads/ancient-pella.jpg","https://nawafir-tours.com/wp-content/uploads/2023/12/Pella-%E2%80%93-Tabaqat-Fahl-02.jpg"],
    "azraq": ["https://dream-jordan.com/images/2021/08/17/azraq-wetland-reserve1.jpg","https://mc-5126cf56-570a-4992-b7aa-ea41-afd-ep-buemfvb4e0c8e9a7.a03.azurefd.net/-/media/Explore-Jordan/Wellness-and-Relaxation/Zen-Dens/Azraq-Wetland-Reserve/azraq-wetland-reserve-Image.jpg?h=580&iar=0&w=870&rev=0cccd42002d446788845cfb4ac93a1af&hash=5ACD05916282DC251AD75AD7F9857AAA"]
  };
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const galleries = new Map();
  const observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
      const gallery = galleries.get(entry.target);
      gallery.visible = entry.isIntersecting;
      if (entry.isIntersecting && !gallery.loaded) {
        gallery.loaded = true;
        gallery.show(0);
      }
    }
  }, { threshold: 0.35 });

  for (const chapter of document.querySelectorAll(".jordan-chapters > .jordan-chapter")) {
    const sources = images[chapter.id];
    if (!sources) continue;
    const frame = chapter.querySelector(".jordan-photo");
    const photo = frame.querySelector("img");
    const originalCredit = frame.querySelector("figcaption");
    const slides = [...sources, photo.src];
    const controls = document.createElement("div");
    controls.className = "jordan-gallery-controls";
    controls.innerHTML = '<button type="button" data-previous></button><span data-gallery-count></span><button type="button" data-next></button><button type="button" data-rotation></button>';
    const [previous, next, rotation] = controls.querySelectorAll("button");
    const count = controls.querySelector("[data-gallery-count]");
    const credit = document.createElement("a");
    credit.className = "jordan-gallery-source";
    credit.target = "_blank";
    credit.rel = "noopener noreferrer";
    credit.hidden = true;
    frame.append(controls, credit);
    let current = slides.length - 1;
    let request = 0;
    let loading = false;
    let paused = false;
    let failures = new Set();

    function update() {
      const ar = document.documentElement.lang === "ar";
      const rtl = document.documentElement.dir === "rtl";
      previous.textContent = rtl ? "›" : "‹";
      next.textContent = rtl ? "‹" : "›";
      previous.setAttribute("aria-label", ar ? "الصورة السابقة" : "Previous photo");
      next.setAttribute("aria-label", ar ? "الصورة التالية" : "Next photo");
      rotation.textContent = paused ? "▶" : "Ⅱ";
      rotation.setAttribute("aria-label", paused ? (ar ? "شغّل التبديل التلقائي" : "Resume slideshow") : (ar ? "أوقف التبديل التلقائي" : "Pause slideshow"));
      rotation.hidden = reducedMotion.matches;
      credit.textContent = ar ? "مصدر الصورة" : "Photo source";
      const available = slides.length - failures.size;
      const position = slides.slice(0, current + 1).filter((_, i) => !failures.has(i)).length;
      const format = new Intl.NumberFormat(ar ? "ar-JO" : "en");
      count.textContent = format.format(position) + " / " + format.format(available);
      controls.hidden = available < 2;
    }

    const gallery = {
      visible: false,
      loaded: false,
      async show(target, direction = 1) {
        const token = ++request;
        loading = true;
        for (let tries = 0; tries < slides.length; tries++) {
          const index = (target + tries * direction + slides.length) % slides.length;
          if (failures.has(index)) continue;
          const candidate = new Image();
          candidate.src = slides[index];
          try {
            await candidate.decode();
          } catch {
            if (request !== token) return;
            failures.add(index);
            continue;
          }
          if (request !== token) return;
          current = index;
          photo.src = slides[index];
          const external = index !== slides.length - 1;
          const place = chapter.querySelector("h2");
          photo.alt = place.textContent.trim();
          credit.hidden = !external;
          if (external) credit.href = slides[index];
          if (originalCredit) originalCredit.hidden = external;
          break;
        }
        if (request !== token) return;
        loading = false;
        update();
      }
    };
    previous.addEventListener("click", () => gallery.show(current - 1, -1));
    next.addEventListener("click", () => gallery.show(current + 1));
    rotation.addEventListener("click", () => { paused = !paused; update(); });
    document.addEventListener("roamly:languagechange", update);
    reducedMotion.addEventListener("change", update);
    setInterval(() => {
      if (gallery.visible && !loading && !paused && !reducedMotion.matches && !document.hidden &&
          !frame.matches(":hover, :focus-within")) gallery.show(current + 1);
    }, 5500);
    galleries.set(frame, gallery);
    observer.observe(frame);
    update();
  }
})();