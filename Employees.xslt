<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="xml" indent="yes" encoding="utf-8"/>
  <xsl:strip-space elements="*"/>
  <xsl:key name="kEmployees" match="//item" use="concat(@name,'|',@surname)"/>
  <xsl:template match="/">
    <Employees>
      <xsl:for-each select="//item[generate-id() = generate-id(key('kEmployees', concat(@name,'|',@surname))[1])]">
        <Employee>
          <xsl:attribute name="name"><xsl:value-of select="@name"/></xsl:attribute>
          <xsl:attribute name="surname"><xsl:value-of select="@surname"/></xsl:attribute>
          <xsl:for-each select="key('kEmployees', concat(@name,'|',@surname))">
            <salary>
              <xsl:attribute name="amount"><xsl:value-of select="@amount"/></xsl:attribute>
              <xsl:attribute name="mount">
                <xsl:choose>
                  <xsl:when test="local-name(..) != 'Pay'"><xsl:value-of select="local-name(..)"/></xsl:when>
                  <xsl:otherwise><xsl:value-of select="@mount"/></xsl:otherwise>
                </xsl:choose>
              </xsl:attribute>
            </salary>
          </xsl:for-each>
        </Employee>
      </xsl:for-each>
    </Employees>
  </xsl:template>
</xsl:stylesheet>
