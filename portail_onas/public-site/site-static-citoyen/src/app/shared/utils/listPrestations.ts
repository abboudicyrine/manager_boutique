export const listPrestation: Array<any> = [
    {
        "lib_fr":"Débouchage externe",
        "lib_ar":"إزالة سدادة خارجية",
        "pieces_fournir":[
            {"num":"0","val_fr":"Une demande ordinaire orale ou écrite.","val_ar":"مطلب عادي شفاهي أو كتابي"}
        ],
        "conditions_obt":[
            {"num":"0","val_fr":"Le bouchon doit être sur le réseau public de l'assainissement et à l'extérieur de l'immeuble.","val_ar":"يجب أن تكون السدادة بالشبكة العمومية للتطهير وخارج العقار"}
        ]
    },
    {
        "lib_fr":"Branchement d'un immeuble au réseau public d'assainissement (à usage d'habitation)",
        "lib_ar":"ربط عقار بالشبكة العمومية للتطهير (للسكنى)",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande de branchement sur un imprimé fourni par l'office national de l'assainissement","val_ar":"مطلب ربط على مطبوعة تسلم من طرف الديوان الوطني للتطهير،","document":"demande_branchement.pdf"},
            {"num":"2","val_fr":"Autorisation de bâtir","val_ar":"رخصة بناء"},
            {"num":"3","val_fr":"Copie de la dernière facture d'eau","val_ar":"نسخة لآخر فاتورة ماء"}
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"La possibilité de branchement","val_ar":"توفر إمكانية الربط بالشبكة العمومية للتطهير"},
            {"num":"2","val_fr":"La réalisation du réseau interne jusqu'à la limite de l'immeuble","val_ar":"إتمام إنجاز الشبكة الداخلية إلى حدود العقار"},
            {"num":"3","val_fr":"L'obtention de l'autorisation d'ouverture de la chaussée de la commune ou de la direction régionale de l'équipement","val_ar":"الحصول على ترخيص في فتح الطريق العام من البلدية أو الإدارة الجهوية للتجهيز"},
            {"num":"4","val_fr":"Le branchement à l'eau potable","val_ar":"الربط بالماء الصالح للشراب"},
            {"num":"5","val_fr":"Le paiement des frais de branchement et de réfection de la chaussée auprès de l'Office National de l'Assainissement","val_ar":"دفع مصاريف الربط ومعلوم إصلاح صلب الطريق لدى الديوان الوطني للتطهير"},
        ]
    },
    {
        "lib_fr":"Branchement d'un immeuble au réseau public d'assainissement (à usage autre que d'habitation)",
        "lib_ar":"ربط عقار بالشبكة العمومية للتطهير (للمحلات المعدة لغير السكنى)",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande de branchement sur un imprimé fourni par l'office national de l'assainissement","val_ar":"مطلب ربط على مطبوعة تسلم من طرف الديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Autorisation de bâtir","val_ar":"رخصة بناء"},
            {"num":"3","val_fr":"Copie de la dernière facture d'eau","val_ar":"نسخة لآخر فاتورة ماء"},
            {"num":"4","val_fr":"Cahier des charges","val_ar":"كرّاس الشروط","document":"cahier_des_charges.pdf"},
            {"num":"5","val_fr":"Approbation de l'agence nationale de protection de l'environnement le cas échéant","val_ar":"موافقة الوكالة الوطنية لحماية المحيط عند الاقتضاء"},
            {"num":"6","val_fr":"Dossier relatif au prétraitement le cas échéant","val_ar":"ملف خاص بالمعالجة الأولية عند الاقتضاء"},
            {"num":"7","val_fr":"Dossier ou plan du réseau interne","val_ar":"ملف أو بيان للشبكة الداخلية"}
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"La possibilité de branchement","val_ar":"توفر إمكانية الربط بالشبكة العمومية للتطهير"},
            {"num":"2","val_fr":"La réalisation du réseau interne jusqu'à la limite de l'immeuble","val_ar":"إتمام إنجاز الشبكة الداخلية إلى حدود العقار"},
            {"num":"3","val_fr":"L'obtention de l'autorisation d'ouverture de la chaussée de la commune ou de la direction régionale de l'équipement","val_ar":"الحصول على ترخيص في فتح الطريق العام من البلدية أو الإدارة الجهوية للتجهيز"},
            {"num":"4","val_fr":"Le branchement à l'eau potable","val_ar":"الربط بالماء الصالح للشراب"},
            {"num":"5","val_fr":"Le paiement des frais de branchement et de réfection de la chaussée auprès de l'Office National de l'Assainissement","val_ar":"دفع مصاريف الربط ومعلوم إصلاح صلب الطريق لدى الديوان الوطني للتطهير"},
        ]
    },
    {
        "lib_fr":"Attestation d'approbation de plans d'exécution du réseau d'assainissement au profit des promoteurs et des sociétés immobilières.",
        "lib_ar":"شهادة في المصادقة على أمثلة انجاز شبكة التطهير لفائدة الباعثين والشركات العقارية",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Dossier de l’étude","val_ar":"ملف الدراسة"}
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"L'immeuble doit être situé dans une zone d'intervention de l'office national de l'assainissement","val_ar":"وجود العقار في منطقة تدخل الديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Elaboration d'une étude par un bureau d'Etudes.","val_ar":"القيام بدراسة عن طريق مكتب دراسات"},
        ]
    },
    {
        "lib_fr":"Attestation d'inexistence de réseaux d'assainissement.",
        "lib_ar":"شهادة في عدم وجود تجهيزات التطهير",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président-directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Plan de situation","val_ar":"مثال للموقع"}
        ],
        "conditions_obt":[
            {"num":"0","val_fr":"L'immeuble doit être situé dans une zone d'intervention de l'office national de l'assainissement.","val_ar":"وجود العقار في منطقة تدخل الديوان الوطني للتطهير"},
        ]
    },
    {
        "lib_fr":"Attestation de possibilité d'assainissement du terrain à lotir au profit des promoteurs et sociétés immobilières.",
        "lib_ar":"شهادة في إمكانية تطهير الأرض المزمع تقسيمها لفائدة الباعثين والشركات العقارية",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président-directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Plan de situation","val_ar":"مثال للموقع"}
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"L'immeuble doit être situé dans une zone d'intervention de l'office national de l'assainissement.","val_ar":"وجود العقار في منطقة تدخل الديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Existence de la zone sur le plan d'aménagement","val_ar":"وجود المنطقة في مثال التهيئة"}
        ]
    },
    {
        "lib_fr":"Attestation de raccordement d'un immeuble au réseau public d'assainissement.",
        "lib_ar":"شهادة في ربط عقار بالشبكة العمومية للتطهير",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président-directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":"La dernière facture d'eau","val_ar":"آخر فاتورة ماء"},
            {"num":"3","val_fr":"Plan de situation détaillé","val_ar":"مثال دقيق للموقع"}
        ],
        "conditions_obt":[
            {"num":"0","val_fr":"L'immeuble doit être situé dans une zone d'intervention de l'office national de l'assainissement.","val_ar":"وجود العقار في منطقة تدخل الديوان الوطني للتطهير"},
        ]
    },
    {
        "lib_fr":"Attestation constatant l’acceptation des travaux d'assainissement.",
        "lib_ar":"شهادة في الموافقة على انجاز أشغال التطهير",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président-directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Plan de recollement du réseau exécuté","val_ar":"مثال تطابق للشبكة المنجزة"},
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"L'immeuble doit être situé dans une zone d'intervention de l'office national de l'assainissement.","val_ar":"وجود العقار في منطقة تدخل الديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Réalisation des travaux conformément aux règles en vigueur.","val_ar":"إنجاز الأشغال طبقا للقواعد الجاري بها العمل"},
            {"num":"3","val_fr":"Paiement des frais de raccordement au réseau public d'assainissement.","val_ar":"خلاص مصاريف الربط بالشبكة العمومية للتطهير"},

        ]
    },
    {
        "lib_fr":"Déversement des eaux usées autres que domestiques dans le réseau public de l'assainissement",
        "lib_ar":"سكب المياه المستعملة غير المنزلية بتجهيزات التطهير",
        "pieces_fournir":[
        ],
        "conditions_obt":[
            {"num":"0","val_fr":"Soumis au régime des cahiers des charges","val_ar":"تخضع لنظام كراسات الشروط"},

        ]
    },
    {
        "lib_fr":"Convention pour le déversement des eaux usées provenant d'installations d'assainissement privées dans les stations d'épuration de l'office national de l'assainissement.",
        "lib_ar":"اتفاقية سكب المياه المستعملة المتأتية من تجهيزات التطهير الخاصة في محطات التطهير التابعة للديوان الوطني للتطهير",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande au nom du président-directeur général de l'office national de l'assainissement","val_ar":"مطلب باسم الرئيس المدير العام للديوان الوطني للتطهير"},
            {"num":"2","val_fr":" Autorisation de transport des eaux usées","val_ar":"رخصة في نقل المياه المستعملة"},
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"Conformité de la qualité des eaux usées aux normes en vigueur à l'Office National de l'Assainissement","val_ar":"مطابقة نوعية المياه المستعملة للمواصفات الجاري بها العمل بالديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Etablissement d'une convention avec l'Office National de l'Assainissement","val_ar":"إبرام اتفاقية مع الديوان الوطني للتطهير"},
            {"num":"3","val_fr":"Paiement mensuel des frais de déversement.","val_ar":"الخلاص الشهري لمعلوم السكب"},
        ]
    },
    {
        "lib_fr":"Conventions de l’assistance technique",
        "lib_ar":"اتفاقيات المساندة الفنية",
        "pieces_fournir":[
            {"num":"0","val_fr":"Etude préliminaire de l’étude","val_ar":"دراسة أولية لإنجاز المشروع"},
        ],
        "conditions_obt":[
        ]
    },
    {
        "lib_fr":"Convention établie avec les sociétés de transport agréées  dans le cadre de déversement des eaux usées domestique dans les stations d’épuration de l'office national de l'assainissement.",
        "lib_ar":"اتفاقية سكب المياه المنزلية بمحطات التطهير التابعة للديوان الوطني المبرمة مع شركات نقل المياه المخوّل لها",
        "pieces_fournir":[
            {"num":"1","val_fr":"Demande de déversement des eaux usées domestique dans les stations d’épuration de l'office national de l'assainissement","val_ar":"مطلب في سكب المياه المنزلية المستعملة بمحطات التطهير"},
            {"num":"2","val_fr":"Autorisation de transport des eaux usées domestique","val_ar":"نسخة من رخصة في نقل المياه المنزلية المستعملة"},
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"Conformité de la qualité des eaux usées aux normes en vigueur à l'Office National de l'Assainissement","val_ar":"مطابقة نوعية المياه المستعملة للمواصفات الجاري بها العمل بالديوان الوطني للتطهير"},
            {"num":"2","val_fr":"Etablissement d'une convention avec l'Office National de l'Assainissement","val_ar":"إبرام اتفاقية مع الديوان الوطني للتطهير"},
            {"num":"3","val_fr":"","val_ar":"مصادقة الوكالة الوطنية للتصرف في النفايات على كرّاس الشروط"},
        ]
    },
    {
        "lib_fr":"Convention aux fins de fixer le volume d’eau consommée d’origine autre que le réseau public d’alimentation en eau potable et facturation de la redevance d’assainissement correspondante",
        "lib_ar":"اتفاقية خاصّة بتحديد كميات المياه المستعملة والمتأتية من مصادر ذاتية غير الشبكة العمومية للتزود بالماء الصالح للشراب وفوترة معاليم التطهير المتعلقة بها واستغلالها",
        "pieces_fournir":[
            {"num":"0","val_fr":"Visite sur terrain et fiche technique à remplir","val_ar":"معاينة ميدانية مرفوقة بجذاذة فنية"},
        ],
        "conditions_obt":[
            {"num":"0","val_fr":"Les eaux provenant des sources  autres que le réseau public d’eau potable","val_ar":"وجود مصادر للمياه المستعملة أخرى غير المياه المتأتية من الشركة الوطنية لاستغلال وتوزيع المياه"},
        ]
    },
    {
        "lib_fr":"Convention de déversement des eaux usées industrielles dans la station grappée industrielle",
        "lib_ar":"اتفاقية سكب المياه الصناعية بالمحطات الخاصّة بالصناعيين",
        "pieces_fournir":[
            {"num":"1","val_fr":"Résultas des analyses","val_ar":"نتائج التحاليل"},
            {"num":"2","val_fr":"Fiche technique à remplir","val_ar":"جذاذة فنية يتم تعميرها"},
            {"num":"3","val_fr":"Demande de convention","val_ar":"مطلب اتفاقية"},
        ],
        "conditions_obt":[
            {"num":"1","val_fr":"Conformité de la qualité des eaux usées aux concentrations traitables par la station d’épuration concernée","val_ar":"مطابقة نوعية المياه المستعملة للنسب الممكن معالجتها بالمحطة المعنية"},
            {"num":"2","val_fr":"Etablissement d'une convention avec l'Office National de l'Assainissement","val_ar":"إبرام اتفاقية مع الديوان الوطني للتطهير"},
            {"num":"3","val_fr":"Paiement mensuel des frais de déversement.","val_ar":"الخلاص الشهري لمعلوم السكب"},
            {"num":"4","val_fr":"Respect des conditions de transport des eaux industrielles","val_ar":"احترام شروط نقل المياه الصناعية"},
        ]
    }
]