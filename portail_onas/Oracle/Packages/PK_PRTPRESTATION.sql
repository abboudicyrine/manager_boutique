CREATE OR REPLACE PACKAGE PK_PRTPRESTATION AS
  PROCEDURE GetLastMrd(p_message     OUT VARCHAR2,
                       p_mrd_previous_id OUT number,
                       p_mme_value OUT number,
                       p_spt_id IN number);

  PROCEDURE SimulationFacturation(p_message OUT VARCHAR2,
                                  p_montant OUT number,
                                  p_consommation OUT number,
                                  p_spt_id IN number,
                                  p_sag_id IN number,
                                  p_cpt_tour IN varchar2,
                                  p_new_index IN number,
                                  p_mrd_previous_id IN number);
  
  Procedure SynchroniserReclamations
  (
    p_num_lot in varchar2,
    p_list_reclam_id in varchar2,
    p_list_mcon_id in varchar2,
    p_list_sag_id in varchar2,
    p_list_spt_id in varchar2,
    p_list_comment in varchar2
   );
end PK_PRTPRESTATION;

