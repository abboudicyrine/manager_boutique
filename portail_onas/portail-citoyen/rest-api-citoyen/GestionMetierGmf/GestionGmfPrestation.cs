using System;
using System.Data;
using GMF.GestionMetierGmf;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace GestionMetierGmf {
    public class GestionGmfPrestation {
        public void RecupLastMrdBySpt (SimulationFacture simulationFacture) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTPRESTATION.GetLastMrd ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter pMessage = new OracleParameter ("p_message", OracleDbType.Varchar2, ParameterDirection.Output);
                    OracleParameter pMrdPreviousId = new OracleParameter ("p_mrd_previous_id", OracleDbType.Int32, ParameterDirection.Output);
                    OracleParameter pMmeValue = new OracleParameter ("p_mme_value", OracleDbType.Int32, ParameterDirection.Output);

                    cmd.Parameters.Add (pMessage);
                    cmd.Parameters.Add (pMrdPreviousId);
                    cmd.Parameters.Add (pMmeValue);
                    cmd.Parameters.Add ("p_spt_id", simulationFacture.SptId);
                    cmd.ExecuteNonQuery ();
                    if (!((OracleString) pMessage.Value).IsNull) {
                        simulationFacture.Error = pMessage.Value.ToString ();
                    } else {
                        simulationFacture.MrdPreviousId = ((OracleDecimal) pMrdPreviousId.Value).ToInt32 ();
                        simulationFacture.IndexPrecedent = ((OracleDecimal) pMmeValue.Value).ToInt32 ();
                    }
                }
            }
        }

        public void SimulationFacture (SimulationFacture simulationFacture) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTPRESTATION.SimulationFacturation ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter pMessage = new OracleParameter ("p_message", OracleDbType.Varchar2, ParameterDirection.Output);
                    OracleParameter pMontant = new OracleParameter ("p_montant", OracleDbType.Decimal, ParameterDirection.Output);
                    OracleParameter pConsommation = new OracleParameter ("p_consommation", OracleDbType.Int32, ParameterDirection.Output);

                    cmd.Parameters.Add (pMessage);
                    cmd.Parameters.Add (pMontant);
                    cmd.Parameters.Add (pConsommation);
                    cmd.Parameters.Add ("p_spt_id", simulationFacture.SptId);
                    cmd.Parameters.Add ("p_sag_id", simulationFacture.SagId);
                    cmd.Parameters.Add ("p_cpt_tour", simulationFacture.RetourCompteur);
                    cmd.Parameters.Add ("p_new_index", simulationFacture.IndexCourant);
                    cmd.Parameters.Add ("p_mrd_previous_id", simulationFacture.MrdPreviousId);

                    cmd.ExecuteNonQuery ();
                    if (!((OracleString) pMessage.Value).IsNull) {
                        simulationFacture.Error = pMessage.Value.ToString ();
                    } else {
                        simulationFacture.Montant = ((OracleDecimal) pMontant.Value).ToDouble ();
                        simulationFacture.Consommation = ((OracleDecimal) pConsommation.Value).ToInt32 ();
                    }
                }
            }
        }
    }
}