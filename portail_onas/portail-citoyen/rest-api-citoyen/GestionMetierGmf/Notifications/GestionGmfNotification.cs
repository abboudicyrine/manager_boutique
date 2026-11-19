using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf.Notifications
{
    public class GestionGmfNotification
    {


        public List<Notification> ListNotificationsDepuisGmf()
        {
            List<Notification> listNotification = new List<Notification>();
            Notification notification = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteNotifications();
                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            notification = CreateFromReaderNotifications(reader);
                            listNotification.Add(notification);
                        }
                    }
                }
            }
            return listNotification;
        }



        public List<Notification> ListNotificationsByUserDepuisGmf(string login, string idContrat)
        {
            List<Notification> listNotification = new List<Notification>();
            Notification notification = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = RequeteNotifications();
                    sb.Append(" WHERE  notif.usr = :usr ");
                    if (!String.IsNullOrEmpty(idContrat))
                    {
                        sb.Append(" AND  notif.idAbn = :idSag ");
                    }
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", login);
                    if (!String.IsNullOrEmpty(idContrat))
                    {
                        cmd.Parameters.Add("idSag", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            notification = CreateFromReaderNotifications(reader);
                            listNotification.Add(notification);
                        }
                    }
                }
            }
            return listNotification;
        }


        private StringBuilder RequeteNotifications()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(" SELECT notif.usr, notif.sourcetype, notif.numreroprestationsic, notif.typenotificationsic, ");
            sb.Append("        notif.title, notif.message, notif.date_, notif.lu, notif.idnotificationsic");
            sb.Append(" FROM   v_port_notification_devis notif ");
            return sb;
        }
        private Notification CreateFromReaderNotification(OracleDataReader reader)
        {
            return new Notification
            {
                IdClient = "",
                Usr = OutilData.GetStringFromReader(reader, "usr"),
                Message = OutilData.GetStringFromReader(reader, "message")?.ToString() ?? "",
                Date = OutilData.GetDateTimeFromReader(reader, "date_").ToShortDateString(),
                Demande = OutilData.GetStringFromReader(reader, "title")?.ToString() ?? "",
                Doc = OutilData.GetStringFromReader(reader, "title")?.ToString() ?? "",
                Lu = OutilData.GetStringFromReader(reader, "lu")?.ToString() ?? "",
                SourceType = OutilData.GetStringFromReader(reader, "sourcetype"),
                NumeroPrestationSic = OutilData.GetStringFromReader(reader, "numreroprestationsic"),
                IdNotificationSic = OutilData.GetStringFromReader(reader, "idnotificationsic"),
                TypeNotificationSic = OutilData.GetStringFromReader(reader, "typenotificationsic")
            };
        }
        private Notification CreateFromReaderNotifications(OracleDataReader reader)
        {
            Notification notification = CreateFromReaderNotification(reader);
            return notification;
        }
    }
}