using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf {
    public class GestionGmfFacture {
        public List<Facture> ListHistoFacturesDepuisGmf () {
            List<Facture> listFacture = new List<Facture> ();
            Facture facture = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteHistoFact ();
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            facture = CreateFromReaderHistoFact (reader);
                            listFacture.Add (facture);
                        }
                    }
                }
            }
            return listFacture;
        }

        public List<Facture> ListImpayeesDepuisGmf () {
            List<Facture> listFacture = new List<Facture> ();
            Facture facture = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteImpayees ();
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            facture = CreateFromReaderImpayees (reader);
                            listFacture.Add (facture);
                        }
                    }
                }
            }
            return listFacture;
        }

        public List<Facture> ListHistoFacturesByUserDepuisGmf (string login, string idContrat) {
            List<Facture> listFacture = new List<Facture> ();
            Facture facture = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteHistoFact ();
                    sb.Append (" WHERE  fac.usr = :usr ");
                    if (!string.IsNullOrEmpty(idContrat)) {
                        sb.Append (" AND  fac.idAbn = :idSag ");
                    }
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("usr", login);
                    if (!string.IsNullOrEmpty(idContrat)) {
                        cmd.Parameters.Add ("idSag", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            facture = CreateFromReaderHistoFact (reader);
                            listFacture.Add (facture);
                        }
                    }
                }
            }
            return listFacture;
        }

        public List<Facture> ListImpayeesByUserDepuisGmf (string login, string idContrat) {
            List<Facture> listFacture = new List<Facture> ();
            Facture facture = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteImpayees ();
                    sb.Append (" WHERE  fac.usr = :usr ");
                    if (!string.IsNullOrEmpty(idContrat)) {
                        sb.Append (" AND  fac.idAbn = :idSag ");
                    }
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("usr", login);
                    if (!string.IsNullOrEmpty(idContrat)) {
                        cmd.Parameters.Add ("idSag", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            facture = CreateFromReaderImpayees (reader);
                            listFacture.Add (facture);
                        }
                    }
                }
            }
            return listFacture;
        }

        private StringBuilder RequeteHistoFact () {
            StringBuilder sb = new StringBuilder ();
            sb.Append (" SELECT fac.id, fac.idpayeur, fac.usr, fac.idabn, fac.idpdl, fac.reference, ");
            sb.Append ("        fac.contrat, fac.train, fac.annee, fac.periode, fac.codetype, fac.type, fac.namepayeur, ");
            sb.Append ("        fac.adresspai, fac.datecalc, fac.dateoff, fac.dateexig, fac.mntht, ");
            sb.Append ("        fac.bilid, fac.mnttva, fac.mntttc, fac.mntrst, fac.impayee, fac.nameProp ");
            sb.Append (" FROM   v_port_histofactures fac ");
            return sb;
        }

        private StringBuilder RequeteImpayees () {
            StringBuilder sb = new StringBuilder ();
            sb.Append (" SELECT fac.id, fac.idpayeur, fac.usr, fac.idabn, fac.idpdl, fac.reference, ");
            sb.Append ("        fac.contrat, fac.train, fac.annee, fac.periode, fac.codetype, fac.type, fac.namepayeur, ");
            sb.Append ("        fac.adresspai, fac.datecalc, fac.dateoff, fac.dateexig, fac.mntht, ");
            sb.Append ("        fac.bilid, fac.mnttva, fac.mntttc, fac.mntrst, fac.impayee, fac.bilcancelid, fac.nameProp ");
            sb.Append (" FROM   v_port_impayees fac ");
            return sb;
        }
        private Facture CreateFromReaderHistoFact (OracleDataReader reader) {
            return new Facture {
                    IdBase = OutilData.GetStringFromReader (reader, "id"),
                    IdPayeur = OutilData.GetStringFromReader (reader, "idpayeur"),
                    Usr = OutilData.GetStringFromReader (reader, "usr"),
                    IdAbn = OutilData.GetStringFromReader (reader, "idabn").ToString (),
                    IdPdl = OutilData.GetStringFromReader (reader, "idpdl").ToString (),
                    Reference = OutilData.GetStringFromReader (reader, "reference"),
                    Contrat = OutilData.GetStringFromReader (reader, "contrat"),
                    Train = OutilData.GetStringFromReader (reader, "train"),
                    Annee = OutilData.GetIntFromReader (reader, "annee").ToString (),
                    Periode = OutilData.GetIntFromReader (reader, "periode").ToString (),
                    CodeType = OutilData.GetStringFromReader (reader, "codetype"),
                    Type = OutilData.GetStringFromReader (reader, "type"),
                    NamePayeur = OutilData.GetStringFromReader (reader, "namepayeur"),
                    AdressPai = OutilData.GetStringFromReader (reader, "adresspai"),
                    DateCalc = OutilData.GetDateTimeFromReader (reader, "datecalc").ToShortDateString (),
                    DateOff = OutilData.GetDateTimeFromReader (reader, "dateoff").ToShortDateString (),
                    DateExig = OutilData.GetDateTimeFromReader (reader, "dateexig").ToShortDateString (),
                    IdFactBase = OutilData.GetStringFromReader (reader, "bilid").ToString (),
                    MntHT = OutilData.GetDoubleFromReader (reader, "mntht").ToString (),
                    MntTVA = OutilData.GetDoubleFromReader (reader, "mnttva").ToString (),
                    MntTTC = OutilData.GetDoubleFromReader (reader, "mntttc").ToString (),
                    MntRST = OutilData.GetDoubleFromReader (reader, "mntrst").ToString (),
                    Impayee = OutilData.GetIntFromReader (reader, "impayee").ToString (),
                    NameProp = OutilData.GetStringFromReader (reader, "nameProp")
            };
        }
        private Facture CreateFromReaderImpayees (OracleDataReader reader) {
            Facture facture = CreateFromReaderHistoFact (reader);
            facture.IdFactAvoir = OutilData.GetStringFromReader (reader, "bilcancelid");
            return facture;
        }
    }
}