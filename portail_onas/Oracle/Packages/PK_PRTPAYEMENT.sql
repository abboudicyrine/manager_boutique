create or replace PACKAGE PK_PRTPAYEMENT AS
  PROCEDURE EncaissementWeb
  (
    p_csh_id          out number,
    p_list_deb_id     in varchar2,
    p_list_deb_amount in varchar2,
    p_date            in date,
    p_montant         in number,
    p_autorisation    in varchar2,
    p_type            in varchar2 default 'SPS'
  );
  
  PROCEDURE EncaissementWebSMT
  (
    p_csh_id          out number,
    p_list_deb_id     in varchar2,
    p_date            in date,
    p_montant         in number,
    p_autorisation    in varchar2,
    p_type            in varchar2 default 'SPS'
    );
  --PROCEDURE PayementAncienWeb(p_parms in number);
end PK_PRTPAYEMENT;

