using System;
using System.Collections.Generic;
using System.Text;
using GMF.GestionMetierGmf;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GestionMetierGmf {
    public class GestionGmfSyntheseAbn {
        public SyntheseAbn ListAbnEtPdlDepuisGmf () {
            List<Abonnement> listAbn = new List<Abonnement> ();
            List<PointsDeComptage> listPdl = new List<PointsDeComptage> ();
            SyntheseAbn syntheseAbn = new SyntheseAbn ();
            PointsDeComptage pointsDeComptage = null;
            Abonnement abn = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT idAbn,idPdl,referenceAbn,soldeAbn,nameAbonne,namePayeur, ");
                    sb.Append ("        dateDebut,dateFin,groupFact,offreType,dateDerFact,dateProchFact,  ");
                    sb.Append ("        dateProchRel,modPaie,etapRelance,referencePdl,nameProp,  ");
                    sb.Append ("        adressePdl, etatCpt, compteur, etatCptLe, tournee, ordre,  ");
                    sb.Append ("        diffReleve, dateProchReleve, usr  ");
                    sb.Append (" FROM   V_PORT_ABONNEMENT_PDL ");
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            pointsDeComptage = new PointsDeComptage {
                                IdBase = OutilData.GetStringFromReader (reader, "idPdl").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "referencePdl"),
                                NameProp = OutilData.GetStringFromReader (reader, "nameprop"),
                                Adresse = OutilData.GetStringFromReader (reader, "adressePdl"),
                                Etat = OutilData.GetStringFromReader (reader, "etatCpt"),
                                Compteur = OutilData.GetStringFromReader (reader, "compteur"),
                                EtatCpt = OutilData.GetStringFromReader (reader, "etatCptLe"),
                                Tournee = OutilData.GetStringFromReader (reader, "tournee"),
                                Ordre = OutilData.GetIntFromReader (reader, "ordre").ToString (),
                                DiffReleve = OutilData.GetStringFromReader (reader, "diffreleve"),
                                DateProchReleve = OutilData.GetStringFromReader (reader, "dateprochreleve"),
                                Usr = OutilData.GetStringFromReader (reader, "usr")
                            };

                            listPdl.Add (pointsDeComptage);

                            abn = new Abonnement {
                                IdBase = OutilData.GetStringFromReader (reader, "idAbn").ToString (),
                                IdPdl = OutilData.GetStringFromReader (reader, "idPdl").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "referenceAbn"),
                                SoldeAbn = OutilData.GetDoubleFromReader (reader, "soldeAbn").ToString (),
                                NameAbonne = OutilData.GetStringFromReader (reader, "nameAbonne"),
                                NamePayeur = OutilData.GetStringFromReader (reader, "namepayeur"),
                                DateDebut = OutilData.GetDateTimeFromReader (reader, "dateDebut").ToShortDateString (),
                                DateFin = OutilData.GetDateTimeNullableFromReader (reader, "dateFin") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateFin").Value.ToShortDateString () :
                                "--/--/----",
                                GroupFact = OutilData.GetStringFromReader (reader, "groupFact"),
                                OffreType = OutilData.GetStringFromReader (reader, "offreType"),
                                DateDerFact = OutilData.GetDateTimeNullableFromReader (reader, "dateDerFact") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateDerFact").Value.ToShortDateString () :
                                "--/--/----",
                                DateProchFact = OutilData.GetDateTimeNullableFromReader (reader, "dateProchFact") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateProchFact").Value.ToShortDateString () :
                                "--/--/----",
                                DateProchRel = OutilData.GetDateTimeNullableFromReader (reader, "dateProchRel") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateProchRel").Value.ToShortDateString () :
                                "--/--/----",
                                ModPaie = OutilData.GetStringFromReader (reader, "modPaie"),
                                EtapRelance = OutilData.GetStringFromReader (reader, "etapRelance"),
                                Usr = OutilData.GetStringFromReader (reader, "usr")
                            };

                            listAbn.Add (abn);
                        }
                    }
                }
            }
            syntheseAbn.ListAbonnement = listAbn;
            syntheseAbn.ListPointsDeComptage = listPdl;
            return syntheseAbn;
        }

        public SyntheseAbn ListAbnEtPdlByUserDepuisGmf (string login, long idContrat) {
            List<Abonnement> listAbn = new List<Abonnement> ();
            List<PointsDeComptage> listPdl = new List<PointsDeComptage> ();
            SyntheseAbn syntheseAbn = new SyntheseAbn ();
            PointsDeComptage pointsDeComptage = null;
            Abonnement abn = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT idAbn,idPdl,referenceAbn,soldeAbn,nameAbonne,namePayeur, ");
                    sb.Append ("        dateDebut,dateFin,groupFact,offreType,dateDerFact,dateProchFact,  ");
                    sb.Append ("        dateProchRel,modPaie,etapRelance,referencePdl,nameProp,  ");
                    sb.Append ("        adressePdl, etatCpt, compteur, etatCptLe, tournee, ordre,  ");
                    sb.Append ("        diffReleve, dateProchReleve, usr  ");
                    sb.Append (" FROM   V_PORT_ABONNEMENT_PDL ");
                    sb.Append (" WHERE  usr = :login ");
                    if(idContrat>0){
                        sb.Append (" AND    idAbn = :idContrat ");
                    }
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("login", login);
                    if(idContrat>0){
                        cmd.Parameters.Add ("idContrat", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            pointsDeComptage = new PointsDeComptage {
                                IdBase = OutilData.GetStringFromReader (reader, "idPdl").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "referencePdl"),
                                NameProp = OutilData.GetStringFromReader (reader, "nameprop"),
                                Adresse = OutilData.GetStringFromReader (reader, "adressePdl"),
                                Etat = OutilData.GetStringFromReader (reader, "etatCpt"),
                                Compteur = OutilData.GetStringFromReader (reader, "compteur"),
                                EtatCpt = OutilData.GetStringFromReader (reader, "etatCptLe"),
                                Tournee = OutilData.GetStringFromReader (reader, "tournee"),
                                Ordre = OutilData.GetIntFromReader (reader, "ordre").ToString (),
                                DiffReleve = OutilData.GetStringFromReader (reader, "diffreleve"),
                                DateProchReleve = OutilData.GetStringFromReader (reader, "dateprochreleve"),
                                Usr = OutilData.GetStringFromReader (reader, "usr")
                            };

                            listPdl.Add (pointsDeComptage);

                            abn = new Abonnement {
                                IdBase = OutilData.GetStringFromReader (reader, "idAbn").ToString (),
                                IdPdl = OutilData.GetStringFromReader (reader, "idPdl").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "referenceAbn"),
                                SoldeAbn = OutilData.GetDoubleFromReader (reader, "soldeAbn").ToString (),
                                NameAbonne = OutilData.GetStringFromReader (reader, "nameAbonne"),
                                NamePayeur = OutilData.GetStringFromReader (reader, "namepayeur"),
                                DateDebut = OutilData.GetDateTimeFromReader (reader, "dateDebut").ToShortDateString (),
                                DateFin = OutilData.GetDateTimeNullableFromReader (reader, "dateFin") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateFin").Value.ToShortDateString () :
                                "--/--/----",
                                GroupFact = OutilData.GetStringFromReader (reader, "groupFact"),
                                OffreType = OutilData.GetStringFromReader (reader, "offreType"),
                                DateDerFact = OutilData.GetDateTimeNullableFromReader (reader, "dateDerFact") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateDerFact").Value.ToShortDateString () :
                                "--/--/----",
                                DateProchFact = OutilData.GetDateTimeNullableFromReader (reader, "dateProchFact") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateProchFact").Value.ToShortDateString () :
                                "--/--/----",
                                DateProchRel = OutilData.GetDateTimeNullableFromReader (reader, "dateProchRel") != null ?
                                OutilData.GetDateTimeNullableFromReader (reader, "dateProchRel").Value.ToShortDateString () :
                                "--/--/----",
                                ModPaie = OutilData.GetStringFromReader (reader, "modPaie"),
                                EtapRelance = OutilData.GetStringFromReader (reader, "etapRelance"),
                                Usr = OutilData.GetStringFromReader (reader, "usr")
                            };

                            listAbn.Add (abn);
                        }
                    }
                }
            }
            syntheseAbn.ListAbonnement = listAbn;
            syntheseAbn.ListPointsDeComptage = listPdl;
            return syntheseAbn;
        }

    }
}